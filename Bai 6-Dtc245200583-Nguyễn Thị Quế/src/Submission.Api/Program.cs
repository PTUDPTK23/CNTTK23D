using System.Collections.Concurrent;
using EduSubmit.Contracts;
using Submission.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionPublisher>();
builder.Services.AddSingleton<ConcurrentDictionary<string, SubmissionStatus>>();

var app = builder.Build();

app.MapPost("/submissions", async (
    SubmissionRequest? request,
    SubmissionPublisher publisher,
    ConcurrentDictionary<string, SubmissionStatus> statuses,
    ILogger<Program> logger,
    CancellationToken cancellationToken) =>
{
    if (request is null || string.IsNullOrWhiteSpace(request.AnswerText))
    {
        return Results.BadRequest(new { error = "answerText is required and cannot be empty." });
    }

    if (request.Priority is < 1 or > 3)
    {
        return Results.BadRequest(new { error = "priority must be between 1 and 3." });
    }

    var submittedAt = DateTimeOffset.UtcNow;
    var submissionId = Guid.NewGuid().ToString("N");
    var job = new GradingJob(submissionId, request.AnswerText, request.Priority, submittedAt);

    try
    {
        await publisher.PublishAsync(job, cancellationToken);
    }
    catch (BrokerUnavailableException ex)
    {
        logger.LogError(ex, "Unable to enqueue submission {SubmissionId}", submissionId);
        return Results.Problem(
            title: "Grading queue unavailable",
            detail: "The submission was not accepted because RabbitMQ is unavailable. Retry the request.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    statuses[submissionId] = new SubmissionStatus(submissionId, "Processing", submittedAt);
    var statusUrl = $"/submissions/{submissionId}";
    return Results.Accepted(statusUrl, new SubmissionAccepted(submissionId, "Processing", statusUrl));
});

app.MapGet("/submissions/{id}", (string id, ConcurrentDictionary<string, SubmissionStatus> statuses) =>
    statuses.TryGetValue(id, out var status) ? Results.Ok(status) : Results.NotFound());

app.Run();
