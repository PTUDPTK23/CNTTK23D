using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5300");
builder.Services.AddSignalR();
builder.Services.AddSingleton<NotificationStore>();
builder.Services.AddHostedService<RabbitMqGradedEventSubscriber>();
var app = builder.Build();
app.MapGet("/", () => Results.Ok(new { service = "Notification.Api", student = StudentInfo.Mssv, status = "running" }));
app.MapGet("/api/submissions/{submissionId:int}/notifications", (int submissionId, NotificationStore store) =>
{
    var notification = store.Get(submissionId);
    return notification is null ? Results.NotFound() : Results.Ok(notification);
});
app.MapHub<SubmissionHub>("/hubs/submissions");
app.Run();

public sealed class SubmissionHub : Hub
{
    public Task WatchSubmission(int submissionId) => Groups.AddToGroupAsync(Context.ConnectionId, $"submission:{submissionId}");
}

public sealed class NotificationStore
{
    private readonly ConcurrentDictionary<int, SubmissionNotification> _items = new();
    public void Save(SubmissionGradedEvent e) => _items[e.SubmissionId] = new(e.SubmissionId, e.StudentId, e.Score, e.Status, e.GradedAt);
    public SubmissionNotification? Get(int id) => _items.GetValueOrDefault(id);
}

public sealed class RabbitMqGradedEventSubscriber(
    NotificationStore store,
    IHubContext<SubmissionHub> hub,
    ILogger<RabbitMqGradedEventSubscriber> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost",
            ClientProvidedName = $"Notification.Api-{StudentInfo.Mssv}"
        };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(MessagingNames.NotificationQueue, durable: true, exclusive: false, autoDelete: false, arguments: null, cancellationToken: stoppingToken);
        await channel.QueueBindAsync(MessagingNames.NotificationQueue, MessagingNames.SubmissionEventsExchange, MessagingNames.SubmissionGradedRoutingKey, cancellationToken: stoppingToken);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var graded = JsonSerializer.Deserialize<SubmissionGradedEvent>(Encoding.UTF8.GetString(ea.Body.Span));
            if (graded is null)
            {
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                return;
            }
            store.Save(graded);
            var notification = new SubmissionNotification(graded.SubmissionId, graded.StudentId, graded.Score, graded.Status, graded.GradedAt);
            await hub.Clients.Group($"submission:{graded.SubmissionId}").SendAsync("SubmissionGraded", notification, stoppingToken);
            logger.LogInformation("{Tag} Nhan event submission.graded: submission {SubmissionId} score={Score} -> da gui SignalR", StudentInfo.Tag, graded.SubmissionId, graded.Score);
            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
        };
        await channel.BasicConsumeAsync(MessagingNames.NotificationQueue, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
        logger.LogInformation("{Tag} Notification.Api dang nghe event {RoutingKey}", StudentInfo.Tag, MessagingNames.SubmissionGradedRoutingKey);
        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
    }
}
