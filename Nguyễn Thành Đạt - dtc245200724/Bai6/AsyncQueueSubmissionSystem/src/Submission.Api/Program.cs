using System.Collections.Concurrent;
using EduSubmit.Contracts;
using RabbitMQ.Client.Exceptions;

const string processing = "Processing";
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<RabbitMqPublisher>();
var app = builder.Build();
var submissions = new ConcurrentDictionary<int, SubmissionStatusResponse>();
var lastSubmissionId = 1000;

app.MapGet("/", () => Results.Ok(new { service = "Submission.Api", queue = MessagingNames.GradingQueue }));

app.MapPost("/api/submissions", async (SubmitAssignmentRequest request, RabbitMqPublisher publisher,
    CancellationToken cancellationToken) =>
{
    if (request.AssignmentId <= 0 || string.IsNullOrWhiteSpace(request.StudentId))
    {
        return Results.BadRequest(new { error = "assignmentId phai duong; studentId la bat buoc." });
    }

    if (request.Priority is < 1 or > 3)
    {
        return Results.BadRequest(new { error = "priority chi nhan 1 (thuong), 2 (cao), 3 (khan)." });
    }

    var id = Interlocked.Increment(ref lastSubmissionId);
    var job = new GradingJobMessage(id, request.AssignmentId, request.StudentId, request.AnswerText,
        DateTimeOffset.UtcNow, request.Priority);

    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    timeout.CancelAfter(TimeSpan.FromSeconds(5));
    try
    {
        await publisher.PublishAsync(job, timeout.Token);
    }
    catch (Exception exception) when (exception is BrokerUnreachableException or RabbitMQClientException or TimeoutException ||
        (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
    {
        app.Logger.LogError(exception, "Khong xac nhan duoc viec gui submission {SubmissionId}", id);
        return Results.Problem("Khong xac nhan duoc viec gui bai vao RabbitMQ.",
            title: exception.GetType().Name, statusCode: StatusCodes.Status500InternalServerError);
    }

    submissions[id] = new SubmissionStatusResponse(id, processing);
    var statusUrl = $"/api/submissions/{id}";
    return Results.Accepted(statusUrl, new SubmissionAcceptedResponse(id, processing, statusUrl));
});

app.MapGet("/api/submissions/{submissionId:int}", (int submissionId) =>
    submissions.TryGetValue(submissionId, out var submission) ? Results.Ok(submission) : Results.NotFound());

app.MapPost("/api/submissions/sync-demo", async (CancellationToken cancellationToken) =>
{
    var timer = System.Diagnostics.Stopwatch.StartNew();
    await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
    return Results.Ok(new { status = "Graded", score = 8, elapsedMs = timer.ElapsedMilliseconds });
});

app.Run();
