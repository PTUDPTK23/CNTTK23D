using EduSubmit.Contracts;
using Submission.Api;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();

var app = builder.Build();

app.MapPost("/api/submissions", async (SubmitAssignmentRequest request,
    SubmissionStore store, RabbitMqPublisher publisher, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.StudentId) ||
        string.IsNullOrWhiteSpace(request.AnswerText))
    {
        return Results.BadRequest(new { error = "studentId va answerText la bat buoc." });
    }

    if (request.Priority is < MessagingNames.DefaultPriority or > MessagingNames.MaxPriority)
    {
        return Results.BadRequest(new
        {
            error = "priority chi nhan 1 (thuong), 2 (cao), 3 (khan)."
        });
    }

    var submissionId = store.CreateProcessingSubmission();      // 1 cấp mã
    var job = new GradingJobMessage(submissionId, request.AssignmentId,
        request.StudentId, request.AnswerText, DateTimeOffset.UtcNow, request.Priority);
    await publisher.PublishAsync(job, ct);                      // 2 gửi việc
    return Results.Accepted($"/api/submissions/{submissionId}", // 3 trả 202
        new SubmissionAcceptedResponse(submissionId, "Processing",
            $"/api/submissions/{submissionId}"));
});
app.MapGet("/api/submissions/{submissionId:int}", (int submissionId, SubmissionStore store) =>
    store.GetStatus(submissionId) is { } st
        ? Results.Ok(new SubmissionStatusResponse(submissionId, st)) : Results.NotFound());

app.Run();
