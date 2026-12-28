using System.Collections.Concurrent;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Submission.Api;

if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch { return 1; }
}
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.Services.AddSingleton<QueuePublisher>();
var app = builder.Build();
var submissions = new ConcurrentDictionary<int, SubmissionStatus>();
var nextId = StudentInfo.IdBase;
app.MapHealthChecks("/health");
app.MapGet("/", () => new { service = "Submission.Api (Bai 8)", student = StudentInfo.Mssv, machine = Environment.MachineName });
app.MapPost("/api/submissions", async (SubmitAssignmentRequest? request, QueuePublisher publisher, CancellationToken ct) =>
{
    if (request is null || request.AssignmentId <= 0 || string.IsNullOrWhiteSpace(request.StudentId) || string.IsNullOrWhiteSpace(request.AnswerText))
        return Results.BadRequest(new { error = "assignmentId, studentId and answerText are required" });
    var id = Interlocked.Increment(ref nextId);
    var job = new GradingJob(id, request.AssignmentId, request.StudentId.Trim(), request.AnswerText.Trim(), DateTimeOffset.UtcNow);
    try
    {
        await publisher.PublishAsync(job, ct);
        submissions[id] = new SubmissionStatus(id, job.AssignmentId, job.StudentId, "Processing", job.SubmittedAt);
        return Results.Accepted("/api/submissions/" + id, new { submissionId = id, studentId = job.StudentId, status = "Processing" });
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "{Tag} RabbitMQ chua san sang", StudentInfo.Tag);
        return Results.Problem(title: "RabbitMQ chưa sẵn sàng", detail: ex.GetType().Name, statusCode: 503);
    }
});
app.MapGet("/api/submissions/{id:int}", (int id) =>
    submissions.TryGetValue(id, out var status) ? Results.Ok(status) : Results.NotFound());
app.Run();
return 0;
