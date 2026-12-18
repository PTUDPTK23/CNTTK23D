using EduSubmit.Contracts;
using Submission.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<Step2JobPublisher>();

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new { service = "Submission.Api", status = "Ready" }));

app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request,
    SubmissionStore store,
    Step2JobPublisher publisher,
    CancellationToken cancellationToken) =>
{
    var submissionId = store.CreateProcessingSubmission();
    var job = new GradingJobMessage(
        submissionId,
        request.AssignmentId,
        request.StudentId,
        request.AnswerText,
        DateTimeOffset.UtcNow);

    await publisher.PublishAsync(job, cancellationToken);

    var statusUrl = $"/api/submissions/{submissionId}";
    return Results.Accepted(
        statusUrl,
        new SubmissionAcceptedResponse(submissionId, "Processing", statusUrl));
});

app.MapGet("/api/submissions/{submissionId:int}", (
    int submissionId,
    SubmissionStore store) =>
    store.GetStatus(submissionId) is { } status
        ? Results.Ok(new SubmissionStatusResponse(submissionId, status))
        : Results.NotFound());

app.Run();

// Step 2 keeps the API executable on its own. Step 3 replaces this handoff
// with the RabbitMQ publisher and registers the production publisher in DI.
public sealed class Step2JobPublisher(ILogger<Step2JobPublisher> logger)
{
    public Task PublishAsync(GradingJobMessage job, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        logger.LogInformation(
            "Prepared grading job for submission {SubmissionId} ({StudentId}); RabbitMQ wiring is step 3.",
            job.SubmissionId,
            job.StudentId);
        return Task.CompletedTask;
    }
}
