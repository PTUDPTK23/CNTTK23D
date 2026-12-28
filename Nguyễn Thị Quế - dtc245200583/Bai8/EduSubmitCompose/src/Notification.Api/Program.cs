using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try
    {
        var response = await probe.GetAsync("http://localhost:8080/health");
        return response.IsSuccessStatusCode ? 0 : 1;
    }
    catch
    {
        return 1;
    }
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSignalR();
builder.Services.AddSingleton<NotificationStore>();
builder.Services.AddHostedService<RabbitMqGradedEventSubscriber>();
builder.Services.AddHealthChecks();
var app = builder.Build();
app.MapHealthChecks("/health");
app.MapGet("/", () => Results.Ok(new
{
    service = "Notification.Api",
    student = StudentInfo.Mssv,
    status = "running",
    machine = Environment.MachineName
}));
app.MapGet("/api/submissions/{submissionId:int}/notifications", (int submissionId, NotificationStore store) =>
{
    var message = store.Get(submissionId);
    return message is null ? Results.NotFound() : Results.Ok(message);
});
app.MapHub<SubmissionHub>("/hubs/submissions");
app.Run();
return 0;

public sealed class SubmissionHub : Hub
{
    public Task WatchSubmission(int submissionId)
    {
        Console.WriteLine($"{StudentInfo.Tag} Ket noi {Context.ConnectionId} theo doi {SubmissionGroups.ForSubmission(submissionId)}");
        return Groups.AddToGroupAsync(Context.ConnectionId, SubmissionGroups.ForSubmission(submissionId));
    }
}
public static class SubmissionGroups
{
    public static string ForSubmission(int id) => ForSubmission(id.ToString());
    public static string ForSubmission(string id) => $"submission:{id}";
}
public sealed class NotificationStore
{
    private readonly ConcurrentDictionary<int, SubmissionNotification> _items = new();
    public void Save(SubmissionGradedEvent evt) => _items[evt.SubmissionId] = new(evt.SubmissionId, evt.StudentId, evt.Score, evt.Status, evt.GradedAt);
    public SubmissionNotification? Get(int id) => _items.GetValueOrDefault(id);
}
public sealed class RabbitMqGradedEventSubscriber(IConfiguration configuration, NotificationStore store, IHubContext<SubmissionHub> hub, ILogger<RabbitMqGradedEventSubscriber> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { HostName = configuration["RabbitMq:HostName"] ?? "localhost", ClientProvidedName = $"Notification.Api-{StudentInfo.Mssv}" };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(MessagingNames.NotificationQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
        await channel.QueueBindAsync(MessagingNames.NotificationQueue, MessagingNames.SubmissionEventsExchange, MessagingNames.SubmissionGradedRoutingKey, cancellationToken: stoppingToken);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, e) =>
        {
            var evt = JsonSerializer.Deserialize<SubmissionGradedEvent>(Encoding.UTF8.GetString(e.Body.Span));
            if (evt is null) { await channel.BasicNackAsync(e.DeliveryTag, false, false, stoppingToken); return; }
            try
            {
                await File.AppendAllTextAsync("notifications.jsonl", JsonSerializer.Serialize(evt) + Environment.NewLine, stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "{Tag} Khong ghi duoc notifications.jsonl", StudentInfo.Tag);
                await channel.BasicNackAsync(e.DeliveryTag, false, false, stoppingToken);
                return;
            }
            store.Save(evt);
            var notification = new SubmissionNotification(evt.SubmissionId, evt.StudentId, evt.Score, evt.Status, evt.GradedAt);
            await hub.Clients.Group(SubmissionGroups.ForSubmission(evt.SubmissionId)).SendAsync("SubmissionGraded", notification, stoppingToken);
            logger.LogInformation("{Tag} Nhan event submission.graded: submission {SubmissionId} score={Score} -> da gui SignalR nhom submission:{SubmissionId}", StudentInfo.Tag, evt.SubmissionId, evt.Score, evt.SubmissionId);
            await channel.BasicAckAsync(e.DeliveryTag, false, stoppingToken);
        };
        await channel.BasicConsumeAsync(MessagingNames.NotificationQueue, autoAck: false, consumer, cancellationToken: stoppingToken);
        logger.LogInformation("{Tag} Notification.Api dang nghe event {RoutingKey}", StudentInfo.Tag, MessagingNames.SubmissionGradedRoutingKey);
        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
    }
}
