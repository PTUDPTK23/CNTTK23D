using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch { return 1; }
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();
builder.Services.AddHealthChecks();
var app = builder.Build();
app.MapHealthChecks("/health");

app.MapGet("/", () => $"Submission.Api (Bai 8) {StudentInfo.Tag} dang chay tren may {Environment.MachineName}.");

app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request,
    SubmissionStore store,
    RabbitMqPublisher publisher,
    CancellationToken cancellationToken) =>
{
    var submissionId = store.CreateProcessingSubmission();
    var job = new GradingJobMessage(
        submissionId, request.AssignmentId, request.StudentId,
        request.AnswerText, DateTimeOffset.UtcNow);
    try
    {
        await publisher.PublishAsync(job, cancellationToken);
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
        var reason = $"Không gửi được bài vào RabbitMQ: {exception.Message}";
        store.MarkFailed(submissionId, reason);
        app.Logger.LogError(exception, "{Tag} Khong day duoc submission {SubmissionId} vao RabbitMQ",
            StudentInfo.Tag, submissionId);
        return Results.Json(new { submissionId, status = "Failed", reason }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    app.Logger.LogInformation("{Tag} Nhan bai {SubmissionId}, da day job vao hang doi",
        StudentInfo.Tag, submissionId);
    var statusUrl = $"/api/submissions/{submissionId}";
    return Results.Accepted(statusUrl,
        new SubmissionAcceptedResponse(submissionId, "Processing", statusUrl));
});

app.MapGet("/api/submissions/{submissionId:int}", (int submissionId, SubmissionStore store) =>
{
    var status = store.GetStatus(submissionId);
    return status is null
        ? Results.NotFound()
        : Results.Ok(new { submissionId, status = status.Status, reason = status.Reason });
});

app.Run();
return 0;

public sealed class SubmissionStore
{
    private int _nextSubmissionId = StudentInfo.SubmissionIdBase;
    private readonly ConcurrentDictionary<int, SubmissionState> _statuses = new();

    public int CreateProcessingSubmission()
    {
        var id = Interlocked.Increment(ref _nextSubmissionId);
        _statuses[id] = new SubmissionState("Processing", null);
        return id;
    }

    public void MarkFailed(int submissionId, string reason) =>
        _statuses[submissionId] = new SubmissionState("Failed", reason);

    public SubmissionState? GetStatus(int submissionId) => _statuses.GetValueOrDefault(submissionId);
}

public sealed record SubmissionState(string Status, string? Reason);

public sealed class RabbitMqPublisher(IConfiguration configuration)
{
    private readonly string _hostName = configuration["RabbitMq:HostName"] ?? "localhost";

    public async Task PublishAsync(GradingJobMessage job, CancellationToken cancellationToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _hostName,
            ClientProvidedName = $"Submission.Api-{StudentInfo.Mssv}"
        };
        await using var connection = await factory.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(
            queue: MessagingNames.GradingQueue, durable: true, exclusive: false,
            autoDelete: false, arguments: null, cancellationToken: cancellationToken);
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(job));
        var properties = new BasicProperties
        {
            ContentType = "application/json",
            MessageId = job.SubmissionId.ToString(CultureInfo.InvariantCulture),
            Persistent = true
        };
        await channel.BasicPublishAsync(
            exchange: string.Empty, routingKey: MessagingNames.GradingQueue,
            mandatory: false, basicProperties: properties, body: body,
            cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: MessagingNames.SubmissionEventsExchange, type: ExchangeType.Topic,
            durable: true, autoDelete: false, cancellationToken: cancellationToken);
        var received = new SubmissionReceivedEvent(
            job.SubmissionId, job.AssignmentId, job.StudentId, job.SubmittedAt);
        var eventBody = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(received));
        var eventProperties = new BasicProperties
        {
            ContentType = "application/json",
            MessageId = job.SubmissionId.ToString(CultureInfo.InvariantCulture),
            Type = nameof(SubmissionReceivedEvent),
            Persistent = true
        };
        await channel.BasicPublishAsync(
            exchange: MessagingNames.SubmissionEventsExchange,
            routingKey: MessagingNames.SubmissionReceivedRoutingKey,
            mandatory: false, basicProperties: eventProperties, body: eventBody,
            cancellationToken: cancellationToken);
    }
}
