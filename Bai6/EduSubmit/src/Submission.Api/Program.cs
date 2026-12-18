using EduSubmit.Contracts;
using Submission.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();

var app = builder.Build();
app.MapGet("/", () => Results.Ok(new { service = "Submission.Api", status = "ready" }));

app.MapPost("/api/submissions", SubmitSubmissionAsync);
app.MapGet("/api/submissions/{submissionId:int}", GetSubmissionStatus);

app.Run();

static async Task<IResult> SubmitSubmissionAsync(
    SubmitAssignmentRequest? request,
    SubmissionStore store,
    RabbitMqPublisher publisher,
    HttpContext http)
{
    if (request is null || request.AssignmentId <= 0 ||
        string.IsNullOrWhiteSpace(request.StudentId) || string.IsNullOrWhiteSpace(request.AnswerText))
        return Results.BadRequest(new { error = "assignmentId, studentId va answerText la bat buoc." });

    var submissionId = store.CreateProcessingSubmission();
    var job = new GradingJobMessage(submissionId, request.AssignmentId, request.StudentId,
        request.AnswerText, DateTimeOffset.UtcNow);

    try
    {
        await publisher.PublishAsync(job, http.RequestAborted);
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
        store.SetStatus(submissionId, "QueueUnavailable");
        return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
            title: "Không gửi được bài vào RabbitMQ.");
    }

    var statusUrl = $"/api/submissions/{submissionId}";
    return Results.Accepted(statusUrl,
        new SubmissionAcceptedResponse(submissionId, "Processing", statusUrl));
}

static IResult GetSubmissionStatus(int submissionId, SubmissionStore store) =>
    store.GetStatus(submissionId) is { } status
        ? Results.Ok(new SubmissionStatusResponse(submissionId, status))
        : Results.NotFound();
