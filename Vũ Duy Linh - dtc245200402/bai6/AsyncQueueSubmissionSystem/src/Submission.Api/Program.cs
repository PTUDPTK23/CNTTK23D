using EduSubmit.Contracts;
using Submission.Api;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();

var app = builder.Build();

// GET /
app.MapGet("/", () => Results.Ok(new
{
    service = "Submission.Api",
    status = "Running"
}));

// POST /api/submissions
app.MapPost(
    "/api/submissions",
    async Task<IResult> (
        SubmitAssignmentRequest request,
        SubmissionStore store,
        RabbitMqPublisher publisher,
        CancellationToken ct) =>
    {
        if (request.AssignmentId <= 0 ||
            string.IsNullOrWhiteSpace(request.StudentId) ||
            string.IsNullOrWhiteSpace(request.AnswerText))
        {
            return Results.BadRequest(new
            {
                error = "AssignmentId, StudentId va AnswerText la bat buoc."
            });
        }

        var submissionId =
            store.CreateProcessingSubmission();

        var job = new GradingJobMessage(
            submissionId,
            request.AssignmentId,
            request.StudentId,
            request.AnswerText,
            DateTimeOffset.UtcNow);

        await publisher.PublishAsync(job, ct);

        return Results.Accepted(
            $"/api/submissions/{submissionId}",
            new SubmissionAcceptedResponse(
                submissionId,
                "Processing",
                $"/api/submissions/{submissionId}"
            ));
    });

// GET /api/submissions/{submissionId}
app.MapGet(
    "/api/submissions/{submissionId:int}",
    (int submissionId, SubmissionStore store) =>
    {
        var status = store.GetStatus(submissionId);

        if (status is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(
            new SubmissionStatusResponse(
                submissionId,
                status
            ));
    });

app.Run();