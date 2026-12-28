using System.Collections.Concurrent;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

if (args.Contains("--health")) { Environment.ExitCode = await HealthProbe.RunAsync(); return; }

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<RabbitMqPublisher>();
builder.Services.AddHealthChecks();
var app = builder.Build();
app.MapHealthChecks("/health");

var lastId = StudentInfo.SubmissionIdBase;
var submissions = new ConcurrentDictionary<int, SubmissionStatusResponse>();
app.MapGet("/", () => $"Submission.Api (Bai 8) {StudentInfo.Tag} dang chay.");

app.MapPost("/api/submissions", async (SubmitAssignmentRequest request,
    RabbitMqPublisher publisher, HttpResponse response, CancellationToken ct) =>
{
    if (request.AssignmentId <= 0 || string.IsNullOrWhiteSpace(request.StudentId)
        || string.IsNullOrWhiteSpace(request.AnswerText))
        return Results.BadRequest("Can co assignmentId, studentId va answerText.");

    int id = Interlocked.Increment(ref lastId);
    var job = new GradingJobMessage(id, request.AssignmentId, request.StudentId,
        request.AnswerText, DateTimeOffset.UtcNow);
    try
    {
        await publisher.PublishAsync(job, ct);
    }
    catch (RabbitMQ.Client.Exceptions.BrokerUnreachableException)
        when (app.Configuration.GetValue<bool>("Resilience:Enabled") && !ct.IsCancellationRequested)
    {
        const int retryAfterSeconds = 5;
        submissions[id] = new(id, "Failed");
        response.Headers.RetryAfter = retryAfterSeconds.ToString();
        StudentInfo.Log($"Submission {id} -> 503 Failed, RabbitMQ khong san sang");
        return Results.Json(new
        {
            submissionId = id, student = StudentInfo.Mssv, status = "Failed",
            title = "Hang doi tam thoi khong san sang",
            detail = $"Bai {id} chua duoc nhan cham.", retryAfterSeconds
        }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    submissions[id] = new(id, "Processing");
    var url = $"/api/submissions/{id}";
    StudentInfo.Log($"POST {url} -> 202 Processing");
    return Results.Accepted(url, new SubmissionAcceptedResponse(id, "Processing", url));
});

// Đây là trạng thái tiếp nhận. Kết quả chấm thuộc dịch vụ thông báo.
app.MapGet("/api/submissions/{submissionId:int}", (int submissionId) =>
    submissions.TryGetValue(submissionId, out var item) ? Results.Ok(item) : Results.NotFound());

app.Lifetime.ApplicationStarted.Register(() => StudentInfo.Log($"Submission.Api: {string.Join(", ", app.Urls)}"));
app.Run();

public sealed class RabbitMqPublisher(IConfiguration config)
{
    private readonly ConnectionFactory _factory = new()
    {
        HostName = config["RabbitMq:HostName"] ?? "localhost",
        ClientProvidedName = $"Submission.Api-{StudentInfo.Mssv}"
    };

    public async Task PublishAsync(GradingJobMessage job, CancellationToken ct)
    {
        await using var connection = await _factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(true, true), ct);
        await channel.QueueDeclareAsync(MessagingNames.GradingQueue,
            durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);

        await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange,
            ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: ct);

        var properties = new BasicProperties
        {
            ContentType = "application/json", Persistent = true,
            MessageId = $"{job.SubmissionId}-{job.SubmittedAt.UtcTicks}"
        };
        await channel.BasicPublishAsync("", MessagingNames.GradingQueue, mandatory: true,
            basicProperties: properties, body: JsonSerializer.SerializeToUtf8Bytes(job), cancellationToken: ct);
        StudentInfo.Log($"Job {job.SubmissionId} -> {MessagingNames.GradingQueue}");

        // Job đã vào hàng đợi. Sự kiện thống kê không quyết định việc tiếp nhận bài.
        var received = new SubmissionReceivedEvent(job.SubmissionId,
            job.AssignmentId, job.StudentId, job.SubmittedAt);
        properties.Type = MessagingNames.SubmissionReceivedRoutingKey;
        properties.MessageId = $"received-{properties.MessageId}";
        try
        {
            await channel.BasicPublishAsync(MessagingNames.SubmissionEventsExchange,
                MessagingNames.SubmissionReceivedRoutingKey, mandatory: false,
                basicProperties: properties, body: JsonSerializer.SerializeToUtf8Bytes(received),
                cancellationToken: ct);
            StudentInfo.Log($"Da phat {properties.Type}: {job.SubmissionId}");
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            StudentInfo.Log($"Job {job.SubmissionId} da gui, loi phat su kien: {ex.Message}");
        }
    }
}
