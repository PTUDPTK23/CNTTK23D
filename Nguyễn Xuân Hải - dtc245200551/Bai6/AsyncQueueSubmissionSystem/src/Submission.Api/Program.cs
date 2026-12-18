using System.Collections.Concurrent;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();
var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    service = "EduSubmit - Submission.Api", queue = MessagingNames.GradingQueue,
    student = "Nguyen Xuan Hai - DTC245200551 - CNTT K23D"
}));
app.MapPost("/api/submissions", async (SubmitAssignmentRequest request, SubmissionStore store,
    RabbitMqPublisher publisher, ILogger<Program> logger, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.StudentId) || string.IsNullOrWhiteSpace(request.AnswerText))
        return Results.BadRequest(new { error = "studentId va answerText la bat buoc." });
    if (request.Priority is < 1 or > 3)
        return Results.BadRequest(new { error = "priority chi nhan 1 (thuong), 2 (cao), 3 (khan)." });
    if (request.AssignmentId <= 0)
        return Results.BadRequest(new { error = "assignmentId phai lon hon 0." });

    int id = store.CreateProcessingSubmission();
    var job = new GradingJobMessage(id, request.AssignmentId, request.StudentId,
        request.AnswerText, DateTimeOffset.UtcNow, request.Priority);
    try
    {
        await publisher.PublishAsync(job, ct);
    }
    catch (Exception ex)
    {
        store.Remove(id);
        logger.LogError(ex, "Khong the xac nhan gui submission {Id} vao broker", id);
        if (ct.IsCancellationRequested) throw;
        return Results.Json(new { error = "RabbitMQ khong san sang hoac chua xac nhan thong diep." },
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    return Results.Accepted($"/api/submissions/{id}",
        new SubmissionAcceptedResponse(id, "Processing", $"/api/submissions/{id}"));
});

app.MapGet("/api/submissions/{submissionId:int}", (int submissionId, SubmissionStore store) =>
    store.GetStatus(submissionId) is { } status
        ? Results.Ok(new SubmissionStatusResponse(submissionId, status))
        : Results.NotFound());

app.Run();

public sealed class SubmissionStore
{
    private readonly ConcurrentDictionary<int, string> _items = new();
    private int _next = 1000;
    public int CreateProcessingSubmission()
    {
        int id = Interlocked.Increment(ref _next);
        _items[id] = "Processing";
        return id;
    }
    public string? GetStatus(int id) => _items.TryGetValue(id, out var status) ? status : null;
    public void Remove(int id) => _items.TryRemove(id, out _);
}

public sealed class RabbitMqPublisher(IConfiguration config)
{
    public async Task PublishAsync(GradingJobMessage job, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        var token = timeout.Token;
        var factory = new ConnectionFactory
        {
            HostName = config["RabbitMQ:HostName"] ?? "localhost",
            ClientProvidedName = "Submission.Api",
            RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
        };
        await using var connection = await factory.CreateConnectionAsync(token);
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            cancellationToken: token);
        await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true,
            exclusive: false, autoDelete: false, arguments: null, cancellationToken: token);
        var props = new BasicProperties
        {
            ContentType = "application/json", MessageId = job.SubmissionId.ToString(), Persistent = true
        };
        await channel.BasicPublishAsync(string.Empty, MessagingNames.GradingQueue, true, props,
            JsonSerializer.SerializeToUtf8Bytes(job), token);
    }
}
