using EduSubmit.Contracts;
using RabbitMQ.Client.Exceptions;
using Submission.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();
var app = builder.Build();

// Only enable the original failure modes for the local PT1 and PT2 experiments.
bool lab = app.Configuration.GetValue<bool>("Lab:ReproduceFailures");
app.MapGet("/", () => Results.Ok(new { service = "Submission.Api", queue = MessagingNames.GradingQueue }));

app.MapPost("/api/submissions", async (SubmitAssignmentRequest request,
    SubmissionStore store, RabbitMqPublisher publisher, CancellationToken ct) =>
{
    if (request.AssignmentId < 1 || string.IsNullOrWhiteSpace(request.StudentId))
        return Results.BadRequest(new { error = "Can assignmentId duong va studentId." });
    if (!lab && string.IsNullOrWhiteSpace(request.AnswerText))
        return Results.BadRequest(new { error = "answerText la bat buoc." });
    if (request.Priority is < 1 or > 3)
        return Results.BadRequest(new { error = "priority chi nhan 1, 2 hoac 3." });

    int id = store.Create();
    var job = new GradingJobMessage(id, request.AssignmentId, request.StudentId.Trim(),
        request.AnswerText, DateTimeOffset.UtcNow, request.Priority);
    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
    timeout.CancelAfter(TimeSpan.FromSeconds(6));
    try
    {
        await publisher.PublishAsync(job, timeout.Token);
    }
    catch (Exception ex) when (ex is RabbitMQClientException or IOException or TimeoutException or OperationCanceledException)
    {
        store.Remove(id);
        ct.ThrowIfCancellationRequested();
        int status = lab ? 500 : 503;
        Console.WriteLine($"POST #{id} -> {status} {ex.GetType().Name}");
        return Results.Problem(title: "Khong the xep bai vao hang doi",
            detail: ex.GetType().Name, statusCode: status);
    }
    var url = $"/api/submissions/{id}";
    Console.WriteLine($"POST #{id} {job.StudentId} priority={job.Priority} -> 202 Processing");
    return Results.Accepted(url, new SubmissionAcceptedResponse(id, "Processing", url));
});

app.MapGet("/api/submissions/{id:int}", (int id, SubmissionStore store) =>
    store.Get(id) is { } submission ? Results.Ok(submission) : Results.NotFound());

// Optional callback. Only a worker with the configured key can submit results.
var resultKey = app.Configuration["RESULT_KEY"];
if (!string.IsNullOrWhiteSpace(resultKey))
{
    app.MapPut("/api/submissions/{id:int}/result", (int id, GradeResult result, HttpRequest http,
        SubmissionStore store) =>
    {
        if (http.Headers["X-Result-Key"].ToString() != resultKey) return Results.Unauthorized();
        if (result.Score is < 0 or > 10 || string.IsNullOrWhiteSpace(result.GradedBy))
            return Results.BadRequest();
        return store.Finish(id, result) ? Results.NoContent() : Results.NotFound();
    });
}
app.Run();
