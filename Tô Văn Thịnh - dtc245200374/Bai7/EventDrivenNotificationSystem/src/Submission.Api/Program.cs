using System.Collections.Concurrent;
using EduSubmit.Contracts;
using RabbitMQ.Client.Exceptions;
using Submission.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();
var app = builder.Build();

app.MapGet("/", () => Results.Ok(new { service = "EduSubmit", student = StudentInfo.Mssv }));

app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request,
    SubmissionStore store,
    RabbitMqPublisher publisher,
    CancellationToken cancellationToken) =>
{
    if (request.AssignmentId <= 0 || string.IsNullOrWhiteSpace(request.StudentId))
    {
        return Results.BadRequest("AssignmentId and StudentId are required.");
    }

    if (request.Priority is < 1 or > 3)
    {
        return Results.BadRequest("Priority must be from 1 to 3.");
    }

    var submissionId = store.NextId();
    var job = new GradingJobMessage(
        submissionId, request.AssignmentId, request.StudentId, request.AnswerText, DateTimeOffset.UtcNow, request.Priority);

    try
    {
        await publisher.PublishAsync(job, cancellationToken);
    }
    catch (BrokerUnreachableException)
    {
        return Results.Problem("BrokerUnreachableException", statusCode: StatusCodes.Status500InternalServerError);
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
    private int _lastId = StudentInfo.SubmissionIdBase;

    public int NextId() => Interlocked.Increment(ref _lastId);

    public void MarkProcessing(int submissionId) => _statuses[submissionId] = "Processing";

    public string? GetStatus(int submissionId) => _statuses.GetValueOrDefault(submissionId);
}

