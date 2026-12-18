using EduSubmit.Contracts;
using RabbitMQ.Client.Exceptions;
using Submission.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddSimpleConsole(options =>
{
    options.SingleLine = true;
    options.TimestampFormat = "HH:mm:ss ";
});
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new { service = "EduSubmit", mode = "RabbitMQ" }));

app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request, SubmissionStore store, RabbitMqPublisher publisher, CancellationToken ct) =>
{
    if (request.AssignmentId <= 0 || string.IsNullOrWhiteSpace(request.StudentId))
    {
        return Results.BadRequest(new { error = "assignmentId phai lon hon 0 va studentId la bat buoc." });
    }

    if (request.Priority is < 1 or > 3)
    {
        return Results.BadRequest(new { error = "priority chi nhan 1, 2 hoac 3." });
    }

    // Giữ trường hợp thiếu AnswerText để tái hiện PT1 theo đề bài.
    var submissionId = store.NextId();
    var job = new GradingJobMessage(submissionId, request.AssignmentId, request.StudentId,
        request.AnswerText, DateTimeOffset.UtcNow, request.Priority);

    try
    {
        await publisher.PublishAsync(job, ct);
    }
    catch (BrokerUnreachableException e)
    {
        app.Logger.LogError(e, "RabbitMQ khong nhan submission {Id}", submissionId);
        return Results.Problem(statusCode: StatusCodes.Status500InternalServerError,
            title: nameof(BrokerUnreachableException), detail: "Khong ket noi duoc RabbitMQ.");
    }

    var status = store.MarkProcessing(submissionId);
    var statusUrl = $"/api/submissions/{submissionId}";
    app.Logger.LogInformation("Da xep bai {Id} (priority={Priority}) -> 202, {StatusUrl}",
        submissionId, request.Priority, statusUrl);
    return Results.Accepted(statusUrl, new SubmissionAcceptedResponse(submissionId, status, statusUrl));
});

app.MapGet("/api/submissions/{submissionId:int}", (int submissionId, SubmissionStore store) =>
    store.GetStatus(submissionId) is { } status
        ? Results.Ok(new SubmissionStatusResponse(submissionId, status))
        : Results.NotFound());

app.Run();
