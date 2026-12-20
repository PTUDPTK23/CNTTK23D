using EduSubmit.Contracts;
using RabbitMQ.Client.Exceptions;
using Submission.Api;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<IGradingJobPublisher, RabbitMqPublisher>();

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new { service = "Submission.Api", status = "running" }));

app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request,
    SubmissionStore store,
    IServiceProvider services,
    CancellationToken cancellationToken) =>
{
    if (request.AssignmentId <= 0 ||
        string.IsNullOrWhiteSpace(request.StudentId) ||
        string.IsNullOrWhiteSpace(request.AnswerText))
    {
        return Results.BadRequest(new
        {
            error = "AssignmentId must be > 0, and StudentId and AnswerText must be non-blank."
        });
    }

    if (request.Priority is < 1 or > 3)
    {
        return Results.BadRequest(new
        {
            error = "Priority chi chap nhan gia tri 1, 2 hoac 3."
        });
    }

    var publisher = services.GetService<IGradingJobPublisher>();
    if (publisher is null)
    {
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }

    var submissionId = store.ReserveId();
    var message = new GradingJobMessage(
        submissionId,
        request.AssignmentId,
        request.StudentId,
        request.AnswerText,
        DateTimeOffset.UtcNow,
        request.Priority);

    try
    {
        await publisher.PublishAsync(message, cancellationToken);
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
        throw;
    }
    catch (Exception ex) when (
        ex is BrokerUnreachableException
            or OperationInterruptedException
            or PublishException
            or IOException
            or TimeoutException)
    {
        app.Logger.LogError(ex, "Failed to publish grading job for submission {SubmissionId}.", submissionId);
        return Results.StatusCode(StatusCodes.Status500InternalServerError);
    }

    const string status = "Processing";
    store.SetStatus(submissionId, status);

    var statusUrl = $"/api/submissions/{submissionId}";
    return Results.Accepted(statusUrl, new SubmissionAcceptedResponse(submissionId, status, statusUrl));
});

app.MapGet("/api/submissions/{submissionId:int}", (int submissionId, SubmissionStore store) =>
{
    if (!store.TryGetState(submissionId, out var state) || state is null)
    {
        return Results.NotFound();
    }

    return Results.Ok(new SubmissionStatusResponse(submissionId, state.Status, state.Score));
});

app.MapPut("/api/submissions/{submissionId:int}/result", (
    int submissionId,
    SubmissionResultRequest request,
    SubmissionStore store) =>
{
    if (!string.Equals(request.Status, "Graded", StringComparison.OrdinalIgnoreCase) ||
        request.Score is < 0 or > 10)
    {
        return Results.BadRequest(new
        {
            error = "Status must be 'Graded' and Score must be between 0 and 10."
        });
    }

    const string normalizedStatus = "Graded";
    if (!store.TryUpdateResult(submissionId, normalizedStatus, request.Score))
    {
        return Results.NotFound();
    }

    return Results.Ok(new SubmissionStatusResponse(submissionId, normalizedStatus, request.Score));
});

app.Run();
