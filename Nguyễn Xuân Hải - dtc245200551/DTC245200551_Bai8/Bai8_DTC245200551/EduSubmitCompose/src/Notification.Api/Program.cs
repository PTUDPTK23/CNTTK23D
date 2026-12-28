using System.Collections.Concurrent;
using System.Text.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

if (args.Contains("--health")) { using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) }; try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; } catch { return 1; } }
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.Services.AddSignalR();
builder.Services.AddSingleton<NotificationStore>();
builder.Services.AddHostedService<RabbitMqGradedEventSubscriber>();
var app = builder.Build();
app.MapHealthChecks("/health");
app.MapGet("/", () => Results.Ok(new { service = "Notification.Api", student = StudentInfo.Mssv, machine = Environment.MachineName, status = "running" }));
app.MapGet("/api/submissions/{submissionId:int}/notifications", (int submissionId, NotificationStore store) =>
{
    var message = store.Get(submissionId);
    return message is null ? Results.NotFound() : Results.Ok(message);
});
app.MapHub<SubmissionHub>("/hubs/submissions");
app.Run();

public sealed class SubmissionHub(NotificationStore store) : Hub
{
    public async Task WatchSubmission(int submissionId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, SubmissionGroups.ForSubmission(submissionId));
        Console.WriteLine($"{StudentInfo.Tag} Ket noi theo doi submission:{submissionId}");
        // Nếu worker chấm nhanh hơn lúc client vào nhóm, gửi lại bản đang có trong kho.
        var existing = store.Get(submissionId);
        if (existing is not null) await Clients.Caller.SendAsync("SubmissionGraded", existing);
    }
}
public static class SubmissionGroups
{
    public static string ForSubmission(int id) => $"submission:{id}";
}
public sealed class NotificationStore
{
    private readonly ConcurrentDictionary<int, SubmissionNotification> _items = new();
    public void Save(SubmissionNotification item) => _items[item.SubmissionId] = item;
    public SubmissionNotification? Get(int id) => _items.GetValueOrDefault(id);
}
public sealed class RabbitMqGradedEventSubscriber(IConfiguration configuration,
    NotificationStore store, IHubContext<SubmissionHub> hub, ILogger<RabbitMqGradedEventSubscriber> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMq:HostName"] ?? "localhost",
            ClientProvidedName = $"Notification.Api-{StudentInfo.Mssv}"
        };
        await using var connection = await factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic,
            durable: true, autoDelete: false, cancellationToken: ct);
        await channel.QueueDeclareAsync(MessagingNames.NotificationQueue, durable: true, exclusive: false,
            autoDelete: false, arguments: null, cancellationToken: ct);
        await channel.QueueBindAsync(MessagingNames.NotificationQueue, MessagingNames.SubmissionEventsExchange,
            MessagingNames.SubmissionGradedRoutingKey, cancellationToken: ct);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, e) =>
        {
            SubmissionGradedEvent? evt;
            try { evt = JsonSerializer.Deserialize<SubmissionGradedEvent>(e.Body.Span); }
            catch (JsonException) { evt = null; }
            if (evt is null)
            {
                await channel.BasicNackAsync(e.DeliveryTag, multiple: false, requeue: false, cancellationToken: ct);
                return;
            }
            // BT3 tùy chọn: chạy Notification.Api với --Notifications:WriteJsonl=true.
            if (configuration.GetValue<bool>("Notifications:WriteJsonl"))
            {
                try
                {
                    await File.AppendAllTextAsync("notifications.jsonl", JsonSerializer.Serialize(evt) + Environment.NewLine, ct);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    logger.LogError(ex, "{Tag} Khong ghi duoc notifications.jsonl", StudentInfo.Tag);
                    await channel.BasicNackAsync(e.DeliveryTag, multiple: false, requeue: false, cancellationToken: ct);
                    return;
                }
            }
            var notification = new SubmissionNotification(evt.SubmissionId, evt.StudentId, evt.Score, evt.Status, evt.GradedAt);
            store.Save(notification);
            await hub.Clients.Group(SubmissionGroups.ForSubmission(evt.SubmissionId))
                .SendAsync("SubmissionGraded", notification, ct);
            Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Nhan event submission.graded: submission {evt.SubmissionId} score={evt.Score} -> da gui SignalR");
            await channel.BasicAckAsync(e.DeliveryTag, multiple: false, cancellationToken: ct);
        };
        await channel.BasicConsumeAsync(MessagingNames.NotificationQueue, autoAck: false, consumer: consumer, cancellationToken: ct);
        Console.WriteLine($"{StudentInfo.Tag} Notification.Api dang nghe event {MessagingNames.SubmissionGradedRoutingKey}");
        await Task.Delay(Timeout.InfiniteTimeSpan, ct);
    }
}

return 0;
