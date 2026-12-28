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
app.MapPost("/api/submissions", async (SubmitAssignmentRequest request, SubmissionStore store, RabbitMqPublisher publisher, CancellationToken cancellationToken) =>
{
    var submissionId = store.CreateProcessingSubmission();
    var job = new GradingJobMessage(submissionId, request.AssignmentId, request.StudentId, request.AnswerText, DateTimeOffset.UtcNow);
    try
    {
        await publisher.PublishAsync(job, cancellationToken);
    }
    catch (Exception ex) when (ex is RabbitMQ.Client.Exceptions.BrokerUnreachableException
                               or RabbitMQ.Client.Exceptions.OperationInterruptedException
                               or IOException or TimeoutException)
    {
        store.MarkFailed(submissionId);
        app.Logger.LogError(ex, "{Tag} Khong day duoc bai {SubmissionId} vao RabbitMQ", StudentInfo.Tag, submissionId);
        return Results.Problem(title: "Khong gui duoc bai nop vao RabbitMQ",
            detail: $"Submission {submissionId} da duoc danh dau Failed: {ex.GetType().Name}.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    app.Logger.LogInformation("{Tag} Nhan bai {SubmissionId}, da day job vao hang doi", StudentInfo.Tag, submissionId);
    return Results.Accepted($"/api/submissions/{submissionId}", new SubmissionAcceptedResponse(submissionId, "Processing", $"/api/submissions/{submissionId}"));
});
app.MapGet("/api/submissions/{submissionId:int}", (int submissionId, SubmissionStore store) =>
{
    var status = store.GetStatus(submissionId);
    return status is null ? Results.NotFound() : Results.Ok(new SubmissionStatusResponse(submissionId, status));
});
app.Run();
return 0;

public sealed class SubmissionStore
{
    private int _nextSubmissionId = StudentInfo.SubmissionIdBase;
    private readonly ConcurrentDictionary<int, string> _statuses = new();
    public int CreateProcessingSubmission() { var id = Interlocked.Increment(ref _nextSubmissionId); _statuses[id] = "Processing"; return id; }
    public void MarkFailed(int id) => _statuses[id] = "Failed";
    public string? GetStatus(int id) => _statuses.GetValueOrDefault(id);
}

public sealed class RabbitMqPublisher(IConfiguration configuration)
{
    private readonly string _hostName = configuration["RabbitMq:HostName"] ?? "localhost";
    public async Task PublishAsync(GradingJobMessage job, CancellationToken cancellationToken)
    {
        var factory = new ConnectionFactory { HostName = _hostName, ClientProvidedName = $"Submission.Api-{StudentInfo.Mssv}" };
        await using var connection = await factory.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false, autoDelete: false, arguments: null, cancellationToken: cancellationToken);
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(job));
        var props = new BasicProperties { ContentType = "application/json", MessageId = job.SubmissionId.ToString(CultureInfo.InvariantCulture), Persistent = true };
        await channel.BasicPublishAsync(string.Empty, MessagingNames.GradingQueue, mandatory: false, basicProperties: props, body: body, cancellationToken: cancellationToken);
        await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: cancellationToken);
        var received = new SubmissionReceivedEvent(job.SubmissionId, job.AssignmentId, job.StudentId, job.SubmittedAt);
        var eventBody = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(received));
        var eventProperties = new BasicProperties { ContentType = "application/json", MessageId = job.SubmissionId.ToString(CultureInfo.InvariantCulture), Type = nameof(SubmissionReceivedEvent), Persistent = true };
        await channel.BasicPublishAsync(MessagingNames.SubmissionEventsExchange, MessagingNames.SubmissionReceivedRoutingKey, mandatory: false, basicProperties: eventProperties, body: eventBody, cancellationToken: cancellationToken);
    }
}
