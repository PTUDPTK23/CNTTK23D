
using EduSubmit.Contracts;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();

var app = builder.Build();

app.MapGet("/", () => new
{
    service = "EduSubmit Submission API",
    endpoint = "/api/submissions"
});

app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request,
    SubmissionStore store,
    RabbitMqPublisher publisher,
    CancellationToken ct) =>
{
    // 1. Cấp mã bài nộp
    var submissionId = store.CreateProcessingSubmission();

    // 2. Tạo thông điệp gửi Worker
    var job = new GradingJobMessage(
        submissionId,
        request.AssignmentId,
        request.StudentId,
        request.AnswerText,
        DateTimeOffset.UtcNow);

    // 3. Gửi công việc vào RabbitMQ
    await publisher.PublishAsync(job, ct);

    // 4. Trả HTTP 202 Accepted
    return Results.Accepted(
        $"/api/submissions/{submissionId}",
        new SubmissionAcceptedResponse(
            submissionId,
            "Processing",
            $"/api/submissions/{submissionId}"));
});

app.MapGet("/api/submissions/{submissionId:int}", (
    int submissionId,
    SubmissionStore store) =>
{
    var status = store.GetStatus(submissionId);

    return status is not null
        ? Results.Ok(new SubmissionStatusResponse(submissionId, status))
        : Results.NotFound();
});

app.Run();
