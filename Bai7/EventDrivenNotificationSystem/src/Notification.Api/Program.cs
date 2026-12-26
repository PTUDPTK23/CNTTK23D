using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Services.AddSignalR();
builder.Services.AddSingleton<NotificationStore>();
builder.Services.AddHostedService<RabbitMqGradedEventSubscriber>();
var app = builder.Build();
app.MapGet("/", () => Results.Ok(new { service = "Notification.Api", student = StudentInfo.Mssv, status = "running" }));
app.MapGet("/api/submissions/{submissionId:int}/notifications", (int submissionId, NotificationStore store) =>
{
    var value = store.Get(submissionId);
    return value is null ? Results.NotFound() : Results.Ok(value);
});
app.MapHub<SubmissionHub>("/hubs/submissions");
app.Run();

public sealed class SubmissionHub : Hub
{
    public Task WatchSubmission(int submissionId) => Groups.AddToGroupAsync(Context.ConnectionId, SubmissionGroups.ForSubmission(submissionId));
}
public static class SubmissionGroups { public static string ForSubmission(int id) => $"submission:{id}"; }
public sealed class NotificationStore
{
    private readonly ConcurrentDictionary<int, SubmissionNotification> items = new();
    public void Save(SubmissionGradedEvent evt) => items[evt.SubmissionId] = new(evt.SubmissionId, evt.StudentId, evt.Score, evt.Status, evt.GradedAt);
    public SubmissionNotification? Get(int id) => items.GetValueOrDefault(id);
}
public sealed class RabbitMqGradedEventSubscriber(IConfiguration configuration, NotificationStore store, IHubContext<SubmissionHub> hub, ILogger<RabbitMqGradedEventSubscriber> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var host = configuration["RabbitMq:HostName"] ?? "localhost";
        var factory = new ConnectionFactory { HostName = host, ClientProvidedName = $"Notification.Api-{StudentInfo.Mssv}" };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(MessagingNames.NotificationQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
        await channel.QueueBindAsync(MessagingNames.NotificationQueue, MessagingNames.SubmissionEventsExchange, MessagingNames.SubmissionGradedRoutingKey, cancellationToken: stoppingToken);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            SubmissionGradedEvent? evt;
            try { evt = JsonSerializer.Deserialize<SubmissionGradedEvent>(Encoding.UTF8.GetString(ea.Body.Span)); } catch (JsonException) { evt = null; }
            if (evt is null) { await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false, cancellationToken: stoppingToken); return; }
            store.Save(evt);
            var notification = new SubmissionNotification(evt.SubmissionId, evt.StudentId, evt.Score, evt.Status, evt.GradedAt);
            try
            {
                await File.AppendAllTextAsync("notifications.jsonl", JsonSerializer.Serialize(notification) + Environment.NewLine, stoppingToken);
            }
            catch (IOException ex)
            {
                logger.LogError(ex, "Khong ghi duoc notifications.jsonl cho submission {SubmissionId}", evt.SubmissionId);
                await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false, cancellationToken: stoppingToken);
                return;
            }
            await hub.Clients.Group(SubmissionGroups.ForSubmission(evt.SubmissionId)).SendAsync("SubmissionGraded", notification, stoppingToken);
            logger.LogInformation("{Tag} Nhan event submission.graded: submission {SubmissionId} score={Score} -> da gui SignalR nhom submission:{SubmissionId}", StudentInfo.Tag, evt.SubmissionId, evt.Score, evt.SubmissionId);
            await channel.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
        };
        await channel.BasicConsumeAsync(MessagingNames.NotificationQueue, autoAck: false, consumer, cancellationToken: stoppingToken);
        logger.LogInformation("{Tag} Notification.Api dang nghe event {RoutingKey}", StudentInfo.Tag, MessagingNames.SubmissionGradedRoutingKey);
        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
    }
}


