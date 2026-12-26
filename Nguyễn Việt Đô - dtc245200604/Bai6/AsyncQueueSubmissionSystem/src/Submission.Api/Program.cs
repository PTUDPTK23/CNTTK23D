using EduSubmit.Contracts;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();
builder.WebHost.UseUrls(builder.Configuration["urls"] ?? "http://localhost:5000");
var app = builder.Build();
var pt1 = app.Configuration.GetValue<bool>("PhaThu:PT1");

app.MapGet("/", () => "EduSubmit - API nhan bai, worker cham o nen.");
app.MapPost("/api/submissions", async (SubmitAssignmentRequest request,
    SubmissionStore store, RabbitMqPublisher publisher, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.StudentId) || (!pt1 && string.IsNullOrWhiteSpace(request.AnswerText)))
        return Results.BadRequest(new { error = "studentId va answerText la bat buoc." });
    if (request.Priority is < 1 or > 3)
        return Results.BadRequest(new { error = "priority chi nhan 1..3." });
    var id = store.NextId();
    var job = new GradingJobMessage(id, request.AssignmentId, request.StudentId,
        request.AnswerText, DateTimeOffset.UtcNow, request.Priority);
    await publisher.PublishAsync(job, ct);
    store.MarkProcessing(id);
    var statusUrl = $"/api/submissions/{id}";
    return Results.Accepted(statusUrl, new SubmissionAcceptedResponse(id, "Processing", statusUrl));
});

app.MapGet("/api/submissions/{submissionId:int}", (int submissionId, SubmissionStore store) =>
    store.GetStatus(submissionId) is { } status
        ? Results.Ok(new SubmissionStatusResponse(submissionId, status))
        : Results.NotFound());

app.Run();
