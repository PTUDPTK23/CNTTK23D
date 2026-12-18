using System.Collections.Concurrent;
using EduSubmit.Contracts;
using RabbitMQ.Client.Exceptions;
using Submission.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();
var app = builder.Build();

app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request,
    SubmissionStore store,
    RabbitMqPublisher publisher,
    CancellationToken cancellationToken) =>
{
    if (request.AssignmentId <= 0 || string.IsNullOrWhiteSpace(request.StudentId) ||
        string.IsNullOrWhiteSpace(request.AnswerText))
    {
        return Results.BadRequest("AssignmentId, StudentId, and AnswerText are required.");
    }

    var submissionId = store.NextId();
    var job = new GradingJobMessage(
        submissionId, request.AssignmentId, request.StudentId, request.AnswerText, DateTimeOffset.UtcNow);

    try
    {
        await publisher.PublishAsync(job, cancellationToken);
    }
    catch (BrokerUnreachableException)
    {
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }

    store.MarkProcessing(submissionId);
    var statusUrl = $"/api/submissions/{submissionId}";
    return Results.Accepted(statusUrl, new SubmissionAcceptedResponse(submissionId, "Processing", statusUrl));
});

app.MapGet("/api/submissions/{submissionId:int}", (int submissionId, SubmissionStore store) =>
    store.GetStatus(submissionId) is { } status
        ? Results.Ok(new SubmissionStatusResponse(submissionId, status))
        : Results.NotFound());

app.Run();

sealed class SubmissionStore
{
    private readonly ConcurrentDictionary<int, string> _statuses = new();
    private int _lastId = 1000;

    public int NextId() => Interlocked.Increment(ref _lastId);

    public void MarkProcessing(int submissionId) => _statuses[submissionId] = "Processing";

    public string? GetStatus(int submissionId) => _statuses.GetValueOrDefault(submissionId);
}
