using System.Collections.Concurrent;
using Bai7.Common;
using EduSubmit.Contracts;
using RabbitMQ.Client.Exceptions;

if (args.Contains("--health"))
{
    try
    {
        using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1;
    }
    catch { return 1; }
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.WebHost.UseUrls(builder.Configuration["urls"] ?? "http://localhost:5200");
var app = builder.Build();
app.MapHealthChecks("/health");
var statuses = new ConcurrentDictionary<int, SubmissionStatusResponse>();
var nextId = StudentInfo.SubmissionIdBase;

app.MapGet("/", () => Results.Ok(new { service = "Submission.Api", student = StudentInfo.Mssv, status = "running" }));

app.MapPost("/api/submissions", async (SubmitAssignmentRequest request, CancellationToken ct) =>
{
    if (request.AssignmentId < 1 || string.IsNullOrWhiteSpace(request.StudentId) ||
        string.IsNullOrWhiteSpace(request.AnswerText))
        return Results.BadRequest(new { error = "assignmentId, studentId va answerText la bat buoc." });

    var id = Interlocked.Increment(ref nextId);
    var job = new GradingJobMessage(id, request.AssignmentId, request.StudentId, request.AnswerText,
        DateTimeOffset.UtcNow, Guid.NewGuid());

    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
    timeout.CancelAfter(TimeSpan.FromSeconds(5));
    try
    {
        await using var connection = await Broker.ConnectAsync("Submission.Api", timeout.Token);
        await using var channel = await Broker.OpenPublisherAsync(connection, timeout.Token);
        await Broker.DeclareQueueAsync(channel, MessagingNames.GradingQueue, timeout.Token);
        await Broker.PublishAsync(channel, string.Empty, MessagingNames.GradingQueue, job.JobId.ToString("N"), job,
            mandatory: true, ct: timeout.Token);

        // The job is already accepted. Analytics is an independent observer.
        try
        {
            await Broker.DeclareTopicAsync(channel, MessagingNames.SubmissionEventsExchange, timeout.Token);
            var evt = new SubmissionReceivedEvent(id, job.AssignmentId, job.StudentId, job.SubmittedAt, job.JobId);
            await Broker.PublishAsync(channel, MessagingNames.SubmissionEventsExchange,
                MessagingNames.SubmissionReceivedRoutingKey, evt.EventId.ToString("N"), evt, ct: timeout.Token);
        }
        catch (Exception e) when (e is IOException or RabbitMQClientException or TimeoutException or OperationCanceledException)
        {
            app.Logger.LogWarning(e, "Job {SubmissionId} da duoc nhan, khong xac nhan duoc su kien analytics.", id);
        }
    }
    catch (Exception e) when (e is IOException or RabbitMQClientException or TimeoutException ||
        (e is OperationCanceledException && !ct.IsCancellationRequested))
    {
        app.Logger.LogError(e, "Khong xac nhan duoc job {SubmissionId}", id);
        statuses[id] = new SubmissionStatusResponse(id, "Failed");
        return Results.Json(new { submissionId = id, status = "Failed", reason = e.GetType().Name },
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    statuses[id] = new SubmissionStatusResponse(id, "Processing");
    var url = $"/api/submissions/{id}";
    return Results.Accepted(url, new SubmissionAcceptedResponse(id, "Processing", url));
});

app.MapGet("/api/submissions/{id:int}", (int id) =>
    statuses.TryGetValue(id, out var status) ? Results.Ok(status) : Results.NotFound());

app.Run();
return 0;
