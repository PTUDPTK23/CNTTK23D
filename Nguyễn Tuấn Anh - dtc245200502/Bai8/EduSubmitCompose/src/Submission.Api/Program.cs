using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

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

builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();
builder.Services.AddHealthChecks(); // Bai 8 - Ma nguon 8.8

var app = builder.Build();
app.MapHealthChecks("/health");     // Bai 8: Docker hoi "con song khong?"

app.MapGet("/", () => $"Submission.Api (Bai 8) {StudentInfo.Tag} dang chay tren may {Environment.MachineName}.");

app.MapPost("/api/submissions", async (
    CreateSubmissionRequest req,
    SubmissionStore store,
    RabbitMqPublisher publisher,
    IConfiguration config,
    ILogger<Program> logger,
    CancellationToken ct) =>
{
    if (req.AssignmentId <= 0 || string.IsNullOrWhiteSpace(req.StudentId) || string.IsNullOrWhiteSpace(req.AnswerText))
        return Results.BadRequest(new { error = "assignmentId, studentId, answerText la bat buoc." });

    var record = store.Create(req);
    var job = new GradeSubmissionJob(
        record.SubmissionId,
        record.AssignmentId,
        record.StudentId,
        record.AnswerText,
        record.SubmittedAt);

    var return503 = config.GetValue("Resilience:Return503OnBrokerError", false);
    if (!return503)
    {
        // Che do mac dinh (Bai 7 / PT3): khong bat loi broker -> tra 500 khi RabbitMQ tat
        await publisher.PublishGradingJobAsync(job, ct);
        logger.LogInformation("{Tag} Da nhan submission {SubmissionId}, da day vao hang doi {Queue}",
            StudentInfo.Tag, record.SubmissionId, RabbitMqNames.GradingJobsQueue);
        return Results.Accepted($"/api/submissions/{record.SubmissionId}", record);
    }

    // Che do BT3: bat loi khong gui duoc job -> danh dau bai "Failed" va tra 503 ro rang
    try
    {
        await publisher.PublishGradingJobAsync(job, ct);
        logger.LogInformation("{Tag} Da nhan submission {SubmissionId}, da day vao hang doi {Queue}",
            StudentInfo.Tag, record.SubmissionId, RabbitMqNames.GradingJobsQueue);
        return Results.Accepted($"/api/submissions/{record.SubmissionId}", record);
    }
    catch (Exception ex)
    {
        store.MarkFailed(record.SubmissionId);
        logger.LogError(ex, "{Tag} Khong gui duoc submission {SubmissionId} len RabbitMQ -> danh dau Failed",
            StudentInfo.Tag, record.SubmissionId);

        return Results.Json(new
        {
            student = StudentInfo.Mssv,
            title = "Hang doi tam thoi khong san sang",
            detail = $"Bai {record.SubmissionId} chua duoc nhan cham do khong ket noi duoc RabbitMQ ({ex.GetType().Name}). Vui long thu lai.",
            submissionId = record.SubmissionId,
            status = "Failed",
            retryAfterSeconds = 5
        }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.MapGet("/api/submissions/{id:int}", (int id, SubmissionStore store) =>
{
    return store.TryGet(id, out var record)
        ? Results.Ok(record)
        : Results.NotFound(new { error = $"Khong tim thay submission {id}" });
});

app.Run();
return 0;

public sealed class SubmissionStore
{
    private int _nextId = StudentInfo.IdBase;
    private readonly ConcurrentDictionary<int, SubmissionRecord> _items = new();

    public SubmissionRecord Create(CreateSubmissionRequest req)
    {
        var id = Interlocked.Increment(ref _nextId);
        var record = new SubmissionRecord(id, req.AssignmentId, req.StudentId, req.AnswerText, "Processing", DateTimeOffset.Now);
        _items[id] = record;
        return record;
    }

    public bool TryGet(int id, out SubmissionRecord? record) => _items.TryGetValue(id, out record);

    public void MarkFailed(int id)
    {
        if (_items.TryGetValue(id, out var existing))
            _items[id] = existing with { Status = "Failed" };
    }
}

public sealed class RabbitMqPublisher(IConfiguration configuration)
{
    private readonly string _hostName = configuration["RabbitMq:HostName"] ?? "localhost";

    public async Task PublishGradingJobAsync(GradeSubmissionJob job, CancellationToken ct)
    {
        var factory = new ConnectionFactory { HostName = _hostName };
        await using var connection = await factory.CreateConnectionAsync($"Submission.Api-{StudentInfo.Mssv}", ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);

        await channel.QueueDeclareAsync(
            queue: RabbitMqNames.GradingJobsQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: ct);

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(job));
        var props = new BasicProperties { Persistent = true };

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: RabbitMqNames.GradingJobsQueue,
            mandatory: false,
            basicProperties: props,
            body: body,
            cancellationToken: ct);
    }
}
