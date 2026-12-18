using EduSubmit.Contracts;
using Submission.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();

var app = builder.Build();

app.MapPost("/api/submissions", async (SubmitAssignmentRequest request,
    SubmissionStore store, RabbitMqPublisher publisher, CancellationToken ct) =>
{
    if (request.Priority is < 1 or > 3)
    {
        return Results.BadRequest(new { error = "Priority must be between 1 and 3." });
    }

    var submissionId = store.CreateProcessingSubmission();       // 1 cap ma
    var job = new GradingJobMessage(submissionId, request.AssignmentId,
        request.StudentId, request.AnswerText, DateTimeOffset.UtcNow, request.Priority);
    await publisher.PublishAsync(job, ct);                       // 2 gui viec
    return Results.Accepted($"/api/submissions/{submissionId}",  // 3 tra 202
        new SubmissionAcceptedResponse(submissionId, "Processing",
            $"/api/submissions/{submissionId}"));
});

app.MapGet("/api/submissions/{submissionId:int}", (int submissionId, SubmissionStore store) =>
    store.GetStatus(submissionId) is { } st
        ? Results.Ok(new SubmissionStatusResponse(submissionId, st)) : Results.NotFound());

app.Run();
