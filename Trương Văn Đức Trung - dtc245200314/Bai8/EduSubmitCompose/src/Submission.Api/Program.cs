using System.Collections.Concurrent;
using EduSubmit.Contracts;
using RabbitMQ.Client.Exceptions;
using static EduSubmit.Contracts.StudentInfo;

if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch (HttpRequestException) { return 1; }
    catch (TaskCanceledException) { return 1; }
}
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<JobPublisher>();
builder.Services.AddHealthChecks();
var app = builder.Build();
app.MapHealthChecks("/health");
int lastId = SubmissionIdBase;
var submissions = new ConcurrentDictionary<int, SubmissionStatusResponse>();

app.MapGet("/", () => $"Submission.Api (Bai 8) {Tag} dang chay tren may {Environment.MachineName}.");
app.MapGet("/api/submissions/{id:int}", (int id) =>
    submissions.TryGetValue(id, out var status) ? Results.Ok(status) : Results.NotFound());

app.MapPost("/api/submissions", async (SubmitAssignmentRequest input, JobPublisher publisher,
    CancellationToken cancellation) =>
{
    if (input.AssignmentId < 1 || string.IsNullOrWhiteSpace(input.StudentId)
        || string.IsNullOrWhiteSpace(input.AnswerText))
        return Results.BadRequest(new { error = "Can assignmentId, studentId va answerText." });

    int id = Interlocked.Increment(ref lastId);
    var job = new GradingJobMessage(id, input.AssignmentId, input.StudentId.Trim(),
        input.AnswerText, DateTimeOffset.UtcNow);
    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
    timeout.CancelAfter(TimeSpan.FromSeconds(10));
    try { await publisher.Enqueue(job, timeout.Token); }
    catch (Exception ex) when (ex is RabbitMQClientException or IOException or OperationCanceledException or TimeoutException)
    {
        cancellation.ThrowIfCancellationRequested();
        Log($"Khong gui duoc job {id}: {ex.GetType().Name}");
        return Results.Problem("Broker khong san sang", statusCode: 503);
    }
    submissions[id] = new(id, "Processing");
    string url = $"/api/submissions/{id}";
    Log($"POST {id} student={job.StudentId} -> 202 Processing");
    return Results.Accepted(url, new SubmissionAcceptedResponse(id, "Processing", url));
});
Log("Submission.Api | POST /api/submissions | GET /api/submissions/{id}");
app.Run();
return 0;
