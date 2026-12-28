using System.Collections.Concurrent;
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
        using var response = await probe.GetAsync("http://localhost:8080/health");
        return response.IsSuccessStatusCode ? 0 : 1;
    }
    catch (HttpRequestException) { return 1; }
    catch (OperationCanceledException) { return 1; }
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSignalR();
builder.Services.AddSingleton<ConcurrentDictionary<int, SubmissionGraded>>();
builder.Services.AddHostedService<GradedSubscriber>();
builder.Services.AddHealthChecks();
var app = builder.Build();
app.MapHealthChecks("/health");

app.MapGet("/", () => new { service = "Notification.Api", student = StudentInfo.Mssv, status = "running", machine = Environment.MachineName });
app.MapGet("/api/submissions/{id:int}/notifications",
    (int id, ConcurrentDictionary<int, SubmissionGraded> store) =>
        store.TryGetValue(id, out var notification)
            ? Results.Ok(notification) : Results.NotFound());
app.MapHub<SubmissionHub>("/hubs/submissions");
app.Run(app.Configuration["urls"] ?? "http://localhost:5300");

return 0;

public sealed class SubmissionHub : Hub
{
    public Task WatchSubmission(int id) =>
        Groups.AddToGroupAsync(Context.ConnectionId, MessagingNames.Group(id));
}

public sealed class GradedSubscriber(
    IConfiguration configuration,
    ConcurrentDictionary<int, SubmissionGraded> store,
    IHubContext<SubmissionHub> hub) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMQ:HostName"] ?? "127.0.0.1",
            ClientProvidedName = $"Notification.Api-{StudentInfo.Mssv}"
        };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.ExchangeDeclareAsync(MessagingNames.Exchange, ExchangeType.Topic, durable: true,
            cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(MessagingNames.NotificationQueue, true, false, false,
            cancellationToken: stoppingToken);
        await channel.QueueBindAsync(MessagingNames.NotificationQueue, MessagingNames.Exchange,
            MessagingNames.GradedKey, cancellationToken: stoppingToken);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            SubmissionGraded? message;
            try { message = JsonSerializer.Deserialize<SubmissionGraded>(delivery.Body.Span); }
            catch (JsonException) { message = null; }
            if (message is null)
            {
                await channel.BasicNackAsync(delivery.DeliveryTag, false, false);
                return;
            }

            if (!store.ContainsKey(message.SubmissionId))
            {
                await hub.Clients.Group(MessagingNames.Group(message.SubmissionId))
                    .SendAsync("SubmissionGraded", message, stoppingToken);
                store[message.SubmissionId] = message;
                Console.WriteLine($"{StudentInfo.Tag} Nhan event submission.graded: {message.SubmissionId}, score={message.Score}. Da gui SignalR.");
            }
            await channel.BasicAckAsync(delivery.DeliveryTag, false);
        };
        await channel.BasicConsumeAsync(MessagingNames.NotificationQueue, false, consumer,
            cancellationToken: stoppingToken);
        Console.WriteLine($"{StudentInfo.Tag} Notification.Api dang nghe {MessagingNames.GradedKey}");
        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
    }
}
