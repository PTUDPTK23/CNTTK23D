using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSignalR();
builder.Services.AddSingleton<NotificationStore>();
builder.Services.AddHostedService<GradedEventSubscriber>();
var app = builder.Build();
app.MapGet("/health", () => Results.Ok(new { student = StudentInfo.Mssv, status = "alive" }));
app.MapGet("/", () => Results.Ok(new { service = "Notification.Api", student = StudentInfo.Mssv, status = "running" }));
app.MapGet("/api/submissions/{id:int}/notifications", (int id, NotificationStore store) =>
    store.Get(id) is { } notification ? Results.Ok(notification) : Results.NotFound());
app.MapHub<SubmissionHub>("/hubs/submissions");
app.Run(Environment.GetEnvironmentVariable("ASPNETCORE_URLS") is null ? "http://localhost:5300" : null);

public static class SubmissionGroups
{
    public static string For(int id) => $"submission:{id}";
}

public sealed class SubmissionHub : Hub
{
    public Task WatchSubmission(int id)
    {
        Console.WriteLine($"{StudentInfo.Tag} Ket noi {Context.ConnectionId} theo doi {SubmissionGroups.For(id)}");
        return Groups.AddToGroupAsync(Context.ConnectionId, SubmissionGroups.For(id));
    }
}

public sealed class NotificationStore
{
    private readonly ConcurrentDictionary<int, SubmissionNotification> _items = new();
    public void Save(SubmissionNotification item) => _items[item.SubmissionId] = item;
    public SubmissionNotification? Get(int id) => _items.GetValueOrDefault(id);
}

public sealed class GradedEventSubscriber(IConfiguration configuration, NotificationStore store,
    IHubContext<SubmissionHub> hub, ILogger<GradedEventSubscriber> logger) : BackgroundService
{
    private readonly HashSet<int> _processed = [];
    private readonly SemaphoreSlim _logLock = new(1, 1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await ListenAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "{Tag} Mat ket noi RabbitMQ, thu lai sau 5 giay", StudentInfo.Tag);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task ListenAsync(CancellationToken ct)
    {
        var factory = new ConnectionFactory { HostName = configuration["RabbitMq:HostName"] ?? "localhost",
            ClientProvidedName = $"Notification.Api-{StudentInfo.Mssv}", AutomaticRecoveryEnabled = true };
        await using var connection = await factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic,
            durable: true, autoDelete: false, cancellationToken: ct);
        await channel.QueueDeclareAsync(MessagingNames.NotificationQueue, durable: true, exclusive: false,
            autoDelete: false, cancellationToken: ct);
        await channel.QueueBindAsync(MessagingNames.NotificationQueue, MessagingNames.SubmissionEventsExchange,
            MessagingNames.SubmissionGradedRoutingKey, cancellationToken: ct);
        await channel.BasicQosAsync(0, 1, false, ct);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                var evt = JsonSerializer.Deserialize<SubmissionGradedEvent>(Encoding.UTF8.GetString(delivery.Body.Span))
                    ?? throw new JsonException("Empty event");
                if (!_processed.Contains(evt.SubmissionId))
                {
                    var note = new SubmissionNotification(evt.SubmissionId, evt.StudentId, evt.Score, evt.Status, evt.GradedAt);
                    await _logLock.WaitAsync(ct);
                    try { await File.AppendAllTextAsync("notifications.jsonl", JsonSerializer.Serialize(note) + Environment.NewLine, ct); }
                    finally { _logLock.Release(); }
                    store.Save(note);
                    await hub.Clients.Group(SubmissionGroups.For(evt.SubmissionId)).SendAsync("SubmissionGraded", note, ct);
                    _processed.Add(evt.SubmissionId);
                    logger.LogInformation("{Tag} Nhan submission.graded: submission {Id} score={Score} -> SignalR {Group}",
                        StudentInfo.Tag, evt.SubmissionId, evt.Score, SubmissionGroups.For(evt.SubmissionId));
                }
                await channel.BasicAckAsync(delivery.DeliveryTag, false, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogError(ex, "{Tag} Khong ghi hoac gui thong bao, nack requeue=false", StudentInfo.Tag);
                await channel.BasicNackAsync(delivery.DeliveryTag, false, false, ct);
            }
        };
        await channel.BasicConsumeAsync(MessagingNames.NotificationQueue, false, consumer, cancellationToken: ct);
        logger.LogInformation("{Tag} Notification.Api dang nghe {Key}", StudentInfo.Tag, MessagingNames.SubmissionGradedRoutingKey);
        await Task.Delay(Timeout.InfiniteTimeSpan, ct);
    }
}

