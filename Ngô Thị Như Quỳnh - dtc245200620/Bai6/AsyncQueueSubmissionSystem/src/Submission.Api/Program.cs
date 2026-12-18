using System.Collections.Concurrent;
using EduSubmit.Contracts;
using RabbitMQ.Client.Exceptions;

Console.OutputEncoding = System.Text.Encoding.UTF8;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();
var app = builder.Build();
app.MapGet("/", () => Results.Ok(new { service = "EduSubmit", queue = MessagingNames.GradingQueue }));
app.MapPost("/api/submissions", async (SubmitAssignmentRequest input, SubmissionStore store,
    RabbitMqPublisher publisher, ILogger<Program> logger, CancellationToken ct) =>
{
    if (input.AssignmentId <= 0 || string.IsNullOrWhiteSpace(input.StudentId))
        return Results.BadRequest(new { error = "Cần assignmentId dương và studentId." });
    if (input.Priority is < 1 or > 3)
        return Results.BadRequest(new { error = "priority chỉ nhận giá trị 1–3." });

    var id = store.Create();
    try
    {
        // Bài thực hành PT1 giữ luồng thiếu answerText để quan sát Unacked.
        await publisher.Publish(new(id, input.AssignmentId, input.StudentId.Trim(), input.AnswerText,
            DateTimeOffset.UtcNow, input.Priority), ct);
    }
    catch (BrokerUnreachableException ex)
    {
        store.Remove(id);
        logger.LogWarning("BrokerUnreachableException tại bài {Id}: {Message}", id, ex.Message);
        return Results.Json(new { error = "BrokerUnreachableException", message = "Không kết nối được RabbitMQ." },
            statusCode: 500);
    }
    catch
    {
        store.Remove(id);
        throw;
    }

    var url = $"/api/submissions/{id}";
    logger.LogInformation("POST /api/submissions -> 202, submissionId={Id}, priority={Priority}", id, input.Priority);
    return Results.Accepted(url, new SubmissionAcceptedResponse(id, "Processing", url));
});
app.MapGet("/api/submissions/{id:int}", (int id, SubmissionStore store) =>
    store.Has(id) ? Results.Ok(new SubmissionStatusResponse(id, "Processing")) : Results.NotFound());
app.Run("http://localhost:5000");

sealed class SubmissionStore
{
    private int next = 1000;
    private readonly ConcurrentDictionary<int, byte> pending = new();
    public int Create()
    {
        var id = Interlocked.Increment(ref next);
        pending.TryAdd(id, 0);
        return id;
    }
    public bool Has(int id) => pending.ContainsKey(id);
    public void Remove(int id) => pending.TryRemove(id, out _);
}