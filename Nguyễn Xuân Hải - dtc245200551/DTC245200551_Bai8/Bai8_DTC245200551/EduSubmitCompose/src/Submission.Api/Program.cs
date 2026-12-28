using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using EduSubmit.Contracts;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using RabbitMQ.Client;

if (args.Contains("--health")) { using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) }; try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; } catch { return 1; } }
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();
var app = builder.Build();
app.MapHealthChecks("/health");
app.MapGet("/", () => $"Submission.Api (Bai 8) {StudentInfo.Tag} dang chay tren may {Environment.MachineName}.");

app.MapPost("/api/submissions", async (SubmitAssignmentRequest request, SubmissionStore store,
    RabbitMqPublisher publisher, CancellationToken ct) =>
{
    if (request.AssignmentId <= 0 || string.IsNullOrWhiteSpace(request.StudentId)
        || string.IsNullOrWhiteSpace(request.AnswerText))
        return Results.BadRequest(new { message = "Du lieu nop bai khong hop le." });
    var id = store.CreateProcessingSubmission();
    var job = new GradingJobMessage(id, request.AssignmentId, request.StudentId, request.AnswerText, DateTimeOffset.UtcNow);
    await publisher.PublishAsync(job, ct);
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Nhan bai {id}, da day job vao hang doi; da phat submission.received.");
    return Results.Accepted($"/api/submissions/{id}", new SubmissionAcceptedResponse(id, "Processing", $"/api/submissions/{id}"));
});

app.MapGet("/api/submissions/{submissionId:int}", (int submissionId, SubmissionStore store) =>
{
    var status = store.GetStatus(submissionId);
    return status is null ? Results.NotFound() : Results.Ok(new SubmissionStatusResponse(submissionId, status));
});
app.Run();

public sealed class SubmissionStore
{
    private int _next = StudentInfo.SubmissionIdBase;
    private readonly ConcurrentDictionary<int, string> _statuses = new();
    public int CreateProcessingSubmission()
    {
        var id = Interlocked.Increment(ref _next);
        _statuses[id] = "Processing";
        return id;
    }
    public string? GetStatus(int id) => _statuses.GetValueOrDefault(id);
}
public sealed class RabbitMqPublisher(IConfiguration configuration)
{
    public async Task PublishAsync(GradingJobMessage job, CancellationToken ct)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMq:HostName"] ?? "localhost",
            ClientProvidedName = $"Submission.Api-{StudentInfo.Mssv}"
        };
        await using var connection = await factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false,
            autoDelete: false, arguments: null, cancellationToken: ct);
        var id = job.SubmissionId.ToString(CultureInfo.InvariantCulture);
        var props = new BasicProperties { ContentType = "application/json", MessageId = id, Persistent = true };
        await channel.BasicPublishAsync(exchange: "", routingKey: MessagingNames.GradingQueue,
            mandatory: false, basicProperties: props, body: JsonSerializer.SerializeToUtf8Bytes(job), cancellationToken: ct);

        // BT1: phát sự kiện đã nhận bài, không gọi Analytics.Worker trực tiếp.
        await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic,
            durable: true, autoDelete: false, cancellationToken: ct);
        var received = new SubmissionReceivedEvent(job.SubmissionId, job.AssignmentId, job.StudentId, job.SubmittedAt);
        var evtProps = new BasicProperties { ContentType = "application/json", MessageId = id,
            Type = nameof(SubmissionReceivedEvent), Persistent = true };
        await channel.BasicPublishAsync(exchange: MessagingNames.SubmissionEventsExchange,
            routingKey: MessagingNames.SubmissionReceivedRoutingKey, mandatory: false,
            basicProperties: evtProps, body: JsonSerializer.SerializeToUtf8Bytes(received), cancellationToken: ct);
    }
}

return 0;
