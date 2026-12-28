using EduSubmit.Contracts;
using EduSubmit.Messaging;
using Submission.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<QueuePublisher>();

var app = builder.Build();
app.UseStaticFiles();

app.MapGet("/", () => Results.Ok(new { service = "Submission.Api", status = "running" }));

app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest? request,
    SubmissionStore store,
    QueuePublisher publisher,
    HttpContext context,
    CancellationToken cancellationToken) =>
{
    if (request is null)
    {
        return Results.BadRequest(new { error = "request body is required" });
    }

    if (request.AssignmentId <= 0)
    {
        return Results.BadRequest(new { error = "assignmentId must be a positive number" });
    }

    if (string.IsNullOrWhiteSpace(request.StudentId) || string.IsNullOrWhiteSpace(request.AnswerText))
    {
        return Results.BadRequest(new { error = "studentId and answerText are required" });
    }

    if (request.Priority is < 1 or > QueueTopology.MaxPriority)
    {
        return Results.BadRequest(new { error = "priority must be 1 (low), 2 (normal), or 3 (high)" });
    }

    var submissionId = store.NextId();
    var submittedAt = DateTimeOffset.UtcNow;
    var job = new GradingJobMessage(
        submissionId,
        request.AssignmentId,
        request.StudentId.Trim(),
        request.AnswerText.Trim(),
        submittedAt,
        request.Priority);

    store.AddQueued(job);

    try
    {
        await publisher.PublishAsync(job, cancellationToken);
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
        store.Remove(submissionId);
        throw;
    }
    catch (Exception exception)
    {
        store.Remove(submissionId);
        app.Logger.LogError(exception, "RabbitMQ không nhận submission #{SubmissionId}", submissionId);
        return Results.Problem(
            statusCode: StatusCodes.Status503ServiceUnavailable,
            title: "RabbitMQ chưa sẵn sàng",
            detail: "Submission chưa được chấp nhận; hãy kiểm tra broker rồi gửi lại.");
    }

    var statusUrl = $"/api/submissions/{submissionId}";
    return Results.Accepted(statusUrl, new
    {
        submissionId,
        status = "Queued",
        priority = request.Priority,
        statusUrl
    });
});

app.MapGet("/api/submissions/{submissionId:int}", (int submissionId, SubmissionStore store) =>
{
    var submission = store.Find(submissionId);
    return submission is null ? Results.NotFound() : Results.Ok(submission);
});

app.MapPut("/api/submissions/{submissionId:int}/result", (
    int submissionId,
    GradeResultRequest? result,
    SubmissionStore store) =>
{
    if (result is null || result.Score is < 0 or > 10 || string.IsNullOrWhiteSpace(result.GradedBy))
    {
        return Results.BadRequest(new { error = "score must be 0..10 and gradedBy is required" });
    }

    var updated = store.MarkGraded(submissionId, result);
    return updated is null ? Results.NotFound() : Results.NoContent();
});

app.Run();
