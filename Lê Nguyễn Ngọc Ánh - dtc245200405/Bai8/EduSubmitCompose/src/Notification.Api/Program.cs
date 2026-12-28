using System.Collections.Concurrent;
using System.Text.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch { return 1; }
}
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSignalR();
builder.Services.AddSingleton<NotificationStore>();
builder.Services.AddHostedService<GradedSubscriber>();
builder.Services.AddHealthChecks();
var app = builder.Build();
app.MapHealthChecks("/health");
app.MapGet("/", () => new { service = "Notification.Api", machine = Environment.MachineName, student = StudentInfo.Mssv, status = "running" });
app.MapGet("/api/submissions/{id:int}/notifications", (int id, NotificationStore store) =>
    store.Items.TryGetValue(id, out var result) ? Results.Ok(result) : Results.NotFound());
app.MapHub<SubmissionHub>("/hubs/submissions");
app.Run();
return 0;

public sealed class NotificationStore
{
    public ConcurrentDictionary<int, SubmissionNotification> Items { get; } = new();
}

public sealed class SubmissionHub : Hub
{
    public Task WatchSubmission(int submissionId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, $"submission:{submissionId}");
}

public sealed class GradedSubscriber(IConfiguration config, NotificationStore store, IHubContext<SubmissionHub> hub)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        var factory = new ConnectionFactory
        {
            HostName = config["RabbitMQ:HostName"] ?? "localhost",
            ClientProvidedName = $"Notification.Api-{StudentInfo.Mssv}"
        };
        await using var connection = await factory.CreateConnectionAsync(stop);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stop);
        await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic, durable: true, autoDelete: false);
        await channel.QueueDeclareAsync(MessagingNames.NotificationQueue, durable: true, exclusive: false, autoDelete: false);
        await channel.QueueBindAsync(MessagingNames.NotificationQueue, MessagingNames.SubmissionEventsExchange, MessagingNames.SubmissionGradedRoutingKey);
        await channel.BasicQosAsync(0, 1, false);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            SubmissionGradedEvent? evt;
            try
            {
                evt = JsonSerializer.Deserialize<SubmissionGradedEvent>(delivery.Body.Span);
            }
            catch (JsonException)
            {
                evt = null;
            }
            if (evt is null)
            {
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
                return;
            }
            var result = new SubmissionNotification(evt.SubmissionId, evt.StudentId, evt.Score, evt.Status, evt.GradedAt);
            if (store.Items.TryAdd(evt.SubmissionId, result))
            {
                await hub.Clients.Group($"submission:{evt.SubmissionId}").SendAsync("SubmissionGraded", result, stop);
                Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Nhan event {delivery.RoutingKey}: {evt.SubmissionId} score={evt.Score} -> SignalR");
            }
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        };
        await channel.BasicConsumeAsync(MessagingNames.NotificationQueue, autoAck: false, consumer: consumer, cancellationToken: stop);
        Console.WriteLine($"{StudentInfo.Tag} Notification.Api dang nghe {MessagingNames.SubmissionGradedRoutingKey}");
        await Task.Delay(Timeout.Infinite, stop);
    }
}
