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
        DateTimeOffset.UtcNow);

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
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }

    const string status = "Processing";
    store.SetStatus(submissionId, status);

    var statusUrl = $"/api/submissions/{submissionId}";
    return Results.Accepted(statusUrl, new SubmissionAcceptedResponse(submissionId, status, statusUrl));
});

app.MapGet("/api/submissions/{submissionId:int}", (int submissionId, SubmissionStore store) =>
{
    if (!store.TryGetStatus(submissionId, out var status) || status is null)
    {
        return Results.NotFound();
    }

    return Results.Ok(new SubmissionStatusResponse(submissionId, status));
});

app.Run();
