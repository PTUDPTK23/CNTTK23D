using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

// Bai 8: che do tu kham cho HEALTHCHECK cua Docker (image aspnet khong co curl)
if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try
    {
        return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1;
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
builder.Services.AddHealthChecks(); // Bai 8 - Ma nguon 8.8

var app = builder.Build();
app.MapHealthChecks("/health");     // Bai 8: Docker hoi "con song khong?"

app.MapGet("/", () => Results.Ok(new
{
    service = "Notification.Api",
    student = StudentInfo.Mssv,
    machine = Environment.MachineName,
    hub = "/hubs/submissions"
}));

app.MapGet("/api/submissions/{id:int}/notifications", (int id, NotificationStore store) =>
{
    return store.TryGet(id, out var evt)
        ? Results.Ok(evt)
        : Results.NotFound(new { error = $"Chua co ket qua cham cho submission {id}" });
});

app.MapHub<SubmissionsHub>("/hubs/submissions");

app.Run();
return 0;

public sealed class SubmissionsHub : Hub
{
    public Task JoinSubmissionGroup(int submissionId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, $"submission:{submissionId}");
}

public sealed class NotificationStore
{
    private readonly ConcurrentDictionary<Guid, byte> _seenEvents = new();
    private readonly ConcurrentDictionary<int, SubmissionGradedEvent> _bySubmission = new();

    public bool TryRecord(SubmissionGradedEvent evt)
    {
        if (!_seenEvents.TryAdd(evt.EventId, 0))
            return false; // Chong trung bang EventId (Bai 7)

        _bySubmission[evt.SubmissionId] = evt;
        return true;
    }

    public bool TryGet(int submissionId, out SubmissionGradedEvent? evt) =>
        _bySubmission.TryGetValue(submissionId, out evt);
}

public sealed class RabbitMqGradedEventSubscriber(
    IConfiguration configuration,
    NotificationStore store,
    IHubContext<SubmissionsHub> hub,
    ILogger<RabbitMqGradedEventSubscriber> logger) : BackgroundService
{
    private IConnection? _connection;
    private IChannel? _channel;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var hostName = configuration["RabbitMq:HostName"] ?? "localhost";
        var retryOnStartup = configuration.GetValue("RabbitMq:RetryOnStartup", false);

        var factory = new ConnectionFactory
        {
            HostName = hostName,
            AutomaticRecoveryEnabled = true
        };

        _connection = await ConnectAsync(factory, hostName, retryOnStartup, stoppingToken);
        _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await _channel.ExchangeDeclareAsync(
            exchange: RabbitMqNames.SubmissionEventsExchange,
            type: ExchangeType.Topic,
            durable: true,
            cancellationToken: stoppingToken);

        await _channel.QueueDeclareAsync(
            queue: RabbitMqNames.NotificationGradedQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken);

        await _channel.QueueBindAsync(
            queue: RabbitMqNames.NotificationGradedQueue,
            exchange: RabbitMqNames.SubmissionEventsExchange,
            routingKey: RabbitMqNames.SubmissionGradedRoutingKey,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                var evt = JsonSerializer.Deserialize<SubmissionGradedEvent>(json);
                if (evt is not null && store.TryRecord(evt))
                {
                    var group = $"submission:{evt.SubmissionId}";
                    await hub.Clients.Group(group).SendAsync("SubmissionGraded", evt, stoppingToken);
                    logger.LogInformation(
                        "{Tag} Nhan event submission.graded: submission {SubmissionId} score={Score} -> da gui SignalR nhom {Group}",
                        StudentInfo.Tag, evt.SubmissionId, evt.Score, group);
                }
                await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "{Tag} Loi xu ly event submission.graded", StudentInfo.Tag);
                await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true, cancellationToken: stoppingToken);
            }
        };

        await _channel.BasicConsumeAsync(
            queue: RabbitMqNames.NotificationGradedQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation("{Tag} Notification.Api da ket noi RabbitMQ '{Host}' va dang nghe {Queue}",
            StudentInfo.Tag, hostName, RabbitMqNames.NotificationGradedQueue);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task<IConnection> ConnectAsync(ConnectionFactory factory, string hostName, bool retry, CancellationToken ct)
    {
        if (!retry)
            return await factory.CreateConnectionAsync($"Notification.Api-{StudentInfo.Mssv}", ct);

        const int maxAttempts = 6;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                var conn = await factory.CreateConnectionAsync($"Notification.Api-{StudentInfo.Mssv}", ct);
                if (attempt > 1)
                    logger.LogInformation("{Tag} Ket noi RabbitMQ '{Host}' thanh cong o lan thu {Attempt}.",
                        StudentInfo.Tag, hostName, attempt);
                return conn;
            }
            catch (Exception) when (attempt < maxAttempts)
            {
                var delaySec = Math.Pow(2, attempt - 1) + Random.Shared.NextDouble() * 0.6;
                logger.LogWarning("{Tag} Chua ket noi duoc RabbitMQ '{Host}' (lan {Attempt}/{Max}). Thu lai sau {Delay:F1} s...",
                    StudentInfo.Tag, hostName, attempt, maxAttempts, delaySec);
                await Task.Delay(TimeSpan.FromSeconds(delaySec), ct);
            }
        }
        return await factory.CreateConnectionAsync($"Notification.Api-{StudentInfo.Mssv}", ct);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_channel is not null) await _channel.DisposeAsync();
        if (_connection is not null) await _connection.DisposeAsync();
        await base.StopAsync(cancellationToken);
    }
}
