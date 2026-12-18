using System.Collections.Concurrent;
using EduSubmit.Contracts;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new { service = "Submission.Api", status = "running" }));

app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request,
    SubmissionStore store,
    RabbitMqPublisher publisher,
    CancellationToken ct) =>
{
    var submissionId = store.CreateProcessingSubmission();
    var job = new GradingJobMessage(
        submissionId, request.AssignmentId, request.StudentId,
        request.AnswerText, DateTimeOffset.UtcNow);

    try
    {
        await publisher.PublishAsync(job, ct);
    }
    catch
    {
        store.Remove(submissionId);
        throw;
    }

    var statusUrl = $"/api/submissions/{submissionId}";
    return Results.Accepted(statusUrl,
        new SubmissionAcceptedResponse(submissionId, SubmissionStore.Processing, statusUrl));
});

app.MapGet("/api/submissions/{submissionId:int}", (int submissionId, SubmissionStore store) =>
    store.GetStatus(submissionId) is { } status
        ? Results.Ok(new SubmissionStatusResponse(submissionId, status))
        : Results.NotFound());

app.Run();

public sealed class SubmissionStore
{
    public const string Processing = "Processing";

    private readonly ConcurrentDictionary<int, string> _statuses = new();
    private int _nextSubmissionId = 1000;

    public int CreateProcessingSubmission()
    {
        var submissionId = Interlocked.Increment(ref _nextSubmissionId);
        _statuses[submissionId] = Processing;
        return submissionId;
    }

    public string? GetStatus(int submissionId) =>
        _statuses.TryGetValue(submissionId, out var status) ? status : null;

    public void Remove(int submissionId) => _statuses.TryRemove(submissionId, out _);
}
