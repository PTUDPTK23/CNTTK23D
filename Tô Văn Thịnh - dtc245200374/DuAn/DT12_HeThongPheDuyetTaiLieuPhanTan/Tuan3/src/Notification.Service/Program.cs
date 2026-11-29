using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.Sqlite;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text.Json;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSignalR();
builder.Services.AddSingleton<NotificationStore>();
builder.Services.AddHostedService<NotificationConsumer>();
var app = builder.Build();
app.MapGet("/health", () => Results.Ok(new { status = "running" }));
app.MapGet("/notifications", (string recipient, NotificationStore store) => Results.Ok(store.List(recipient)));
app.MapHub<NotificationHub>("/hubs/notifications");
app.Run();
sealed class NotificationHub : Hub
{
    // Đây là định danh demo, KHÔNG phải xác thực. Không dùng cho dữ liệu thật.
    public Task WatchUser(string recipient)
    {
        if (string.IsNullOrWhiteSpace(recipient) || recipient.Length > 100) throw new HubException("Định danh không hợp lệ.");
        return Groups.AddToGroupAsync(Context.ConnectionId, "user:" + recipient.Trim().ToLowerInvariant());
    }
}
sealed class NotificationStore
{
    private readonly string connectionString;
    public NotificationStore(IConfiguration config, IWebHostEnvironment env)
    {
        var path = Path.GetFullPath(config["DatabasePath"] ?? Path.Combine(env.ContentRootPath, "data", "notifications.db"));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        connectionString = new SqliteConnectionStringBuilder { DataSource = path, DefaultTimeout = 10 }.ToString();
        using var db = Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = "PRAGMA journal_mode=WAL; CREATE TABLE IF NOT EXISTS notifications(eventId TEXT NOT NULL, recipient TEXT NOT NULL, payload TEXT NOT NULL, PRIMARY KEY(eventId,recipient));";
        cmd.ExecuteNonQuery();
    }
    private SqliteConnection Open() { var db = new SqliteConnection(connectionString); db.Open(); return db; }
    public void Save(NotificationDto n)
    {
        using var db = Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = "INSERT OR IGNORE INTO notifications(eventId,recipient,payload) VALUES($id,$recipient,$payload)";
        cmd.Parameters.AddWithValue("$id", n.EventId.ToString()); cmd.Parameters.AddWithValue("$recipient", n.Recipient);
        cmd.Parameters.AddWithValue("$payload", JsonSerializer.Serialize(n)); cmd.ExecuteNonQuery();
    }
    public NotificationDto[] List(string recipient)
    {
        using var db = Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT payload FROM notifications WHERE recipient=$recipient ORDER BY rowid DESC LIMIT 100";
        cmd.Parameters.AddWithValue("$recipient", recipient.Trim().ToLowerInvariant());
        using var reader = cmd.ExecuteReader(); var result = new List<NotificationDto>();
        while (reader.Read()) result.Add(JsonSerializer.Deserialize<NotificationDto>(reader.GetString(0))!);
        return result.ToArray();
    }
}
sealed class NotificationConsumer(NotificationStore store, IHubContext<NotificationHub> hub,
    IConfiguration config, ILogger<NotificationConsumer> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        await Task.Yield();
        while (!stop.IsCancellationRequested)
        {
            try
            {
                var factory = new ConnectionFactory { Uri = new Uri(config["RabbitMq:Uri"]!), AutomaticRecoveryEnabled = false };
                await using var connection = await factory.CreateConnectionAsync(stop);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stop);
                var queue = config["RabbitMq:Queue"]!;
                await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false, cancellationToken: stop);
                await channel.BasicQosAsync(0, 1, false, stop);
                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, ea) =>
                {
                    try
                    {
                        // Deserialize trong callback: bộ nhớ của ea.Body chỉ hợp lệ khi callback còn chạy.
                        var evt = JsonSerializer.Deserialize<DocumentEvent>(ea.Body.Span) ?? throw new JsonException("Sự kiện rỗng.");
                        foreach (var recipient in new[] { evt.Creator, evt.Approver }.Select(x => x.Trim().ToLowerInvariant()).Distinct())
                        {
                            var n = new NotificationDto(evt.EventId, evt.DocumentId, recipient, evt.Status,
                                $"{evt.Title}: {evt.Status}", evt.UpdatedAt);
                            store.Save(n); // Khóa chính chống ghi trùng khi broker giao lại.
                            await hub.Clients.Group("user:" + recipient).SendAsync("DocumentStatusChanged", n, stop);
                        }
                        await channel.BasicAckAsync(ea.DeliveryTag, false, stop);
                    }
                    catch (JsonException ex)
                    {
                        log.LogError("Sự kiện không hợp lệ: {Message}", ex.Message);
                        await channel.BasicNackAsync(ea.DeliveryTag, false, false, stop);
                    }
                    catch (Exception ex)
                    {
                        log.LogWarning("Xử lý sẽ thử lại: {Message}", ex.Message);
                        await Task.Delay(1000, stop);
                        await channel.BasicNackAsync(ea.DeliveryTag, false, true, stop);
                    }
                };
                await channel.BasicConsumeAsync(queue, autoAck: false, consumer: consumer, cancellationToken: stop);
                while (!stop.IsCancellationRequested && connection.IsOpen && channel.IsOpen) await Task.Delay(500, stop);
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                log.LogWarning("Chờ RabbitMQ: {Message}", ex.Message);
                try { await Task.Delay(2000, stop); } catch (OperationCanceledException) { break; }
            }
        }
    }
}
