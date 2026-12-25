using System.Collections.Concurrent;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<RabbitMqPublisher>();
var app = builder.Build();

var lastId = StudentInfo.SubmissionIdBase;
var submissions = new ConcurrentDictionary<int, SubmissionStatusResponse>();
app.MapGet("/", () => $"Submission.Api (Bai 7) {StudentInfo.Tag} dang chay.");

app.MapPost("/api/submissions", async (SubmitAssignmentRequest request,
    RabbitMqPublisher publisher, CancellationToken ct) =>
{
    if (request.AssignmentId <= 0 || string.IsNullOrWhiteSpace(request.StudentId)
        || string.IsNullOrWhiteSpace(request.AnswerText))
        return Results.BadRequest("Can co assignmentId, studentId va answerText.");

    int id = Interlocked.Increment(ref lastId);
    var job = new GradingJobMessage(id, request.AssignmentId, request.StudentId,
        request.AnswerText, DateTimeOffset.UtcNow);
    await publisher.PublishAsync(job, ct);
    submissions[id] = new(id, "Processing");
    var url = $"/api/submissions/{id}";
    StudentInfo.Log($"POST {url} -> 202 Processing");
    return Results.Accepted(url, new SubmissionAcceptedResponse(id, "Processing", url));
});

// Đây là trạng thái tiếp nhận. Kết quả chấm thuộc dịch vụ thông báo.
app.MapGet("/api/submissions/{submissionId:int}", (int submissionId) =>
    submissions.TryGetValue(submissionId, out var item) ? Results.Ok(item) : Results.NotFound());

app.Lifetime.ApplicationStarted.Register(() => StudentInfo.Log($"Submission.Api: {string.Join(", ", app.Urls)}"));
app.Run();

public sealed class RabbitMqPublisher(IConfiguration config)
{
    private readonly ConnectionFactory _factory = new()
    {
        HostName = config["RabbitMq:HostName"] ?? "localhost",
        ClientProvidedName = $"Submission.Api-{StudentInfo.Mssv}"
    };

    public async Task PublishAsync(GradingJobMessage job, CancellationToken ct)
    {
        await using var connection = await _factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(true, true), ct);
        await channel.QueueDeclareAsync(MessagingNames.GradingQueue,
            durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);

        var properties = new BasicProperties
        {
            ContentType = "application/json", Persistent = true,
            MessageId = $"{job.SubmissionId}-{job.SubmittedAt.UtcTicks}"
        };
        await channel.BasicPublishAsync("", MessagingNames.GradingQueue, mandatory: true,
            basicProperties: properties, body: JsonSerializer.SerializeToUtf8Bytes(job), cancellationToken: ct);
        StudentInfo.Log($"Job {job.SubmissionId} -> {MessagingNames.GradingQueue}");
    }
}
