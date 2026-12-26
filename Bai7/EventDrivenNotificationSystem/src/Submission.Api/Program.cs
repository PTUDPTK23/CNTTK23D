using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();
var app = builder.Build();
app.MapGet("/", () => Results.Ok(new { service = "Submission.Api", student = StudentInfo.Mssv, status = "running" }));
app.MapPost("/api/submissions", async (SubmitAssignmentRequest request, SubmissionStore store, RabbitMqPublisher publisher, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.StudentId) || string.IsNullOrWhiteSpace(request.AnswerText)) return Results.BadRequest(new { error = "studentId and answerText are required" });
    var id = store.CreateProcessingSubmission();
    var job = new GradingJobMessage(id, request.AssignmentId, request.StudentId, request.AnswerText, DateTimeOffset.UtcNow);
    await publisher.PublishAsync(job, ct);
    await publisher.PublishReceivedAsync(new SubmissionReceivedEvent(id, request.AssignmentId, request.StudentId, DateTimeOffset.UtcNow), ct);
    app.Logger.LogInformation("{Tag} Nhan bai {SubmissionId}, da day job vao hang doi", StudentInfo.Tag, id);
    return Results.Accepted($"/api/submissions/{id}", new SubmissionAcceptedResponse(id, "Processing", $"/api/submissions/{id}"));
});
app.MapGet("/api/submissions/{submissionId:int}", (int submissionId, SubmissionStore store) =>
{
    var status = store.GetStatus(submissionId);
    return status is null ? Results.NotFound() : Results.Ok(new SubmissionStatusResponse(submissionId, status));
});
app.Run();

public sealed class SubmissionStore
{
    private int nextSubmissionId = StudentInfo.SubmissionIdBase;
    private readonly ConcurrentDictionary<int, string> statuses = new();
    public int CreateProcessingSubmission() { var id = Interlocked.Increment(ref nextSubmissionId); statuses[id] = "Processing"; return id; }
    public string? GetStatus(int id) => statuses.GetValueOrDefault(id);
}
public sealed class RabbitMqPublisher(IConfiguration configuration)
{
    private readonly string hostName = configuration["RabbitMq:HostName"] ?? "localhost";
    public async Task PublishReceivedAsync(SubmissionReceivedEvent evt, CancellationToken ct)
    {
        var factory = new ConnectionFactory { HostName = hostName, ClientProvidedName = $"Submission.Api-{StudentInfo.Mssv}" };
        await using var connection = await factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: ct);
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evt));
        var props = new BasicProperties { ContentType = "application/json", MessageId = evt.SubmissionId.ToString(CultureInfo.InvariantCulture), Type = nameof(SubmissionReceivedEvent), Persistent = true };
        await channel.BasicPublishAsync(MessagingNames.SubmissionEventsExchange, MessagingNames.SubmissionReceivedRoutingKey, false, props, body, ct);
    }
    public async Task PublishAsync(GradingJobMessage job, CancellationToken ct)
    {
        var factory = new ConnectionFactory { HostName = hostName, ClientProvidedName = $"Submission.Api-{StudentInfo.Mssv}" };
        await using var connection = await factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(job));
        var properties = new BasicProperties { ContentType = "application/json", MessageId = job.SubmissionId.ToString(CultureInfo.InvariantCulture), Persistent = true };
        await channel.BasicPublishAsync("", MessagingNames.GradingQueue, mandatory: false, basicProperties: properties, body: body, cancellationToken: ct);
    }
}



