using System.Collections.Concurrent;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();
builder.Services.AddHostedService<GradingResultConsumer>();
var app = builder.Build();

app.MapGet("/", () => Results.Ok(new { service = "EduSubmit Submission API", status = "running" }));
app.MapPost("/api/submissions", async (SubmitAssignmentRequest request, SubmissionStore store, RabbitMqPublisher publisher, CancellationToken cancellationToken) =>
{
    if (request.AssignmentId <= 0 || string.IsNullOrWhiteSpace(request.StudentId) || string.IsNullOrWhiteSpace(request.AnswerText))
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["request"] = ["AssignmentId, StudentId, and AnswerText are required."] });
    if (request.Priority is < 1 or > 3)
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["priority"] = ["Priority must be between 1 and 3."] });

    var id = Guid.NewGuid();
    var job = new GradingJobMessage(id, request.AssignmentId, request.StudentId.Trim(), request.AnswerText.Trim(), DateTimeOffset.UtcNow, request.Priority);
    store.Add(new SubmissionStatusResponse(id, "Queued"));
    await publisher.PublishAsync(job, cancellationToken);
    return Results.Accepted($"/api/submissions/{id}", new SubmissionAcceptedResponse(id, "Queued", $"/api/submissions/{id}"));
});
app.MapGet("/api/submissions/{id:guid}", (Guid id, SubmissionStore store) => store.TryGet(id, out var status) ? Results.Ok(status) : Results.NotFound());
app.Run();

sealed class SubmissionStore
{
    private readonly ConcurrentDictionary<Guid, SubmissionStatusResponse> _items = new();
    public void Add(SubmissionStatusResponse status) => _items[status.SubmissionId] = status;
    public void Complete(GradingCompletedMessage result) => _items[result.SubmissionId] = new SubmissionStatusResponse(result.SubmissionId, "Graded", result.Score, result.WorkerName);
    public bool TryGet(Guid id, out SubmissionStatusResponse status) => _items.TryGetValue(id, out status!);
}

sealed class GradingResultConsumer(SubmissionStore store, IConfiguration configuration, ILogger<GradingResultConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { HostName = configuration["RabbitMQ:HostName"] ?? "localhost", AutomaticRecoveryEnabled = true };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.ExchangeDeclareAsync(MessagingNames.NotificationExchange, ExchangeType.Fanout, durable: true, cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(MessagingNames.NotificationQueue + ".api", durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
        await channel.QueueBindAsync(MessagingNames.NotificationQueue + ".api", MessagingNames.NotificationExchange, string.Empty, cancellationToken: stoppingToken);
        await channel.BasicQosAsync(0, 1, false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                var result = JsonSerializer.Deserialize<GradingCompletedMessage>(delivery.Body.Span);
                if (result is null)
                {
                    await channel.BasicNackAsync(delivery.DeliveryTag, false, false, stoppingToken);
                    return;
                }
                store.Complete(result);
                await channel.BasicAckAsync(delivery.DeliveryTag, false, stoppingToken);
            }
            catch (JsonException ex)
            {
                logger.LogWarning(ex, "Discarding invalid grading result");
                await channel.BasicNackAsync(delivery.DeliveryTag, false, false, stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(MessagingNames.NotificationQueue + ".api", autoAck: false, consumer, stoppingToken);
        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
    }
}

sealed class RabbitMqPublisher : IAsyncDisposable
{
    private readonly IConnection _connection;
    private readonly IChannel _channel;

    public RabbitMqPublisher(IConfiguration configuration)
    {
        var factory = new ConnectionFactory { HostName = configuration["RabbitMQ:HostName"] ?? "localhost" };
        _connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();
        _channel = _connection.CreateChannelAsync().GetAwaiter().GetResult();
        _channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?> { ["x-max-priority"] = 3 }).GetAwaiter().GetResult();
    }

    public async Task PublishAsync(GradingJobMessage message, CancellationToken cancellationToken)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(message);
        var properties = new BasicProperties { Persistent = true, ContentType = "application/json", Priority = (byte)message.Priority };
        await _channel.BasicPublishAsync(string.Empty, MessagingNames.GradingQueue, mandatory: true, properties, body, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _channel.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
