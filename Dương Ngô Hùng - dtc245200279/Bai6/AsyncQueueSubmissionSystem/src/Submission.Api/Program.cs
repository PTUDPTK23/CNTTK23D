using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();
var app = builder.Build();

app.MapGet("/", () => "Submission.Api (Bai 6): POST /api/submissions -> 202, viec cham nam trong hang doi " + MessagingNames.GradingQueue);

// Ma nguon 6.11 phan 1: chi ba viec - cap ma, gui viec vao hang doi, tra 202.
app.MapPost("/api/submissions", async (SubmitAssignmentRequest request,
    SubmissionStore store, RabbitMqPublisher publisher, CancellationToken ct) =>
{
    // BT1: kiem tra o cua vao - viec sai khong duoc vao hang doi.
    if (string.IsNullOrWhiteSpace(request.StudentId) || string.IsNullOrWhiteSpace(request.AnswerText))
        return Results.BadRequest(new { error = "studentId va answerText la bat buoc." });
    if (request.Priority is < 1 or > 3)
        return Results.BadRequest(new { error = "priority chi nhan 1 (thuong), 2 (cao), 3 (khan)." });

    var submissionId = store.CreateProcessingSubmission();                        // 1 cap ma
    var job = new GradingJobMessage(submissionId, request.AssignmentId,
        request.StudentId, request.AnswerText, DateTimeOffset.UtcNow, request.Priority);
    await publisher.PublishAsync(job, ct);                                        // 2 gui viec
    return Results.Accepted($"/api/submissions/{submissionId}",                   // 3 tra 202
        new SubmissionAcceptedResponse(submissionId, "Processing", $"/api/submissions/{submissionId}"));
});

app.MapGet("/api/submissions/{submissionId:int}", (int submissionId, SubmissionStore store) =>
    store.GetStatus(submissionId) is { } st
        ? Results.Ok(new SubmissionStatusResponse(submissionId, st))
        : Results.NotFound());

app.Run();

// shortcut: luu trong bo nho, mat khi tat API; he thong that dung CSDL.
public sealed class SubmissionStore
{
    private readonly ConcurrentDictionary<int, string> _statuses = new();
    private int _lastId = 1000;

    public int CreateProcessingSubmission()
    {
        var id = Interlocked.Increment(ref _lastId);   // an toan khi nhieu request cung luc
        _statuses[id] = "Processing";
        return id;
    }

    public string? GetStatus(int id) => _statuses.TryGetValue(id, out var s) ? s : null;
}

// Ma nguon 6.11 phan 2. Giao trinh: mo connection moi lan gui (ro luong truoc, toi uu sau).
public sealed class RabbitMqPublisher(IConfiguration configuration)
{
    private readonly string _hostName = configuration["RabbitMq:HostName"] ?? "localhost";

    public async Task PublishAsync(GradingJobMessage job, CancellationToken ct)
    {
        var factory = new ConnectionFactory { HostName = _hostName };
        await using var connection = await factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false,
            autoDelete: false, arguments: null, cancellationToken: ct);

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(job));
        var props = new BasicProperties
        {
            ContentType = "application/json",
            MessageId = job.SubmissionId.ToString(),
            Persistent = true
        };
        await channel.BasicPublishAsync(string.Empty, MessagingNames.GradingQueue, false, props, body, ct);
    }
}
