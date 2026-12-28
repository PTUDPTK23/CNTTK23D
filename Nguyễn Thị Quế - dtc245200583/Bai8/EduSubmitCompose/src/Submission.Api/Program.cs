using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try
    {
        var response = await probe.GetAsync("http://localhost:8080/health");
        return response.IsSuccessStatusCode ? 0 : 1;
    }
    catch
    {
        return 1;
    }
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();
builder.Services.AddHealthChecks();
var app = builder.Build();
app.MapHealthChecks("/health");
app.Use(async (context, next) =>
{
    try { await next(); }
    catch (BadHttpRequestException) when (!context.Response.HasStarted)
    {
        context.Response.Clear();
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsync("400 Bad Request");
    }
});
app.MapGet("/", () =>
    $"Submission.Api (Bai 8) {StudentInfo.Tag} dang chay tren may {Environment.MachineName}.");
app.MapPost("/api/submissions", async (SubmitAssignmentRequest request, SubmissionStore store, RabbitMqPublisher publisher, CancellationToken ct) =>
{
    var id = store.CreateProcessingSubmission();
    await publisher.PublishAsync(new GradingJobMessage(id, request.AssignmentId, request.StudentId, request.AnswerText, DateTimeOffset.UtcNow), ct);
    await publisher.PublishReceivedAsync(new SubmissionReceivedEvent(id, request.AssignmentId, request.StudentId, DateTimeOffset.UtcNow), ct);
    app.Logger.LogInformation("{Tag} Nhan bai {SubmissionId}, da day job vao hang doi", StudentInfo.Tag, id);
    return Results.Accepted($"/api/submissions/{id}", new SubmissionAcceptedResponse(id, "Processing", $"/api/submissions/{id}"));
});
app.MapGet("/api/submissions/{submissionId:int}", (int submissionId, SubmissionStore store) =>
{
    var status = store.GetStatus(submissionId);
    return status is null ? Results.NotFound() : Results.Ok(new SubmissionStatusResponse(submissionId, status));
});
app.Run();
return 0;

public sealed class SubmissionStore
{
    private int _nextSubmissionId = StudentInfo.SubmissionIdBase;
    private readonly ConcurrentDictionary<int, string> _statuses = new();
    public int CreateProcessingSubmission() { var id = Interlocked.Increment(ref _nextSubmissionId); _statuses[id] = "Processing"; return id; }
    public string? GetStatus(int id) => _statuses.GetValueOrDefault(id);
}

public sealed class RabbitMqPublisher(IConfiguration configuration)
{
    private readonly string _host = configuration["RabbitMq:HostName"] ?? "localhost";
    public async Task PublishAsync(GradingJobMessage job, CancellationToken ct)
    {
        var factory = new ConnectionFactory { HostName = _host, ClientProvidedName = $"Submission.Api-{StudentInfo.Mssv}" };
        await using var connection = await factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(job));
        var props = new BasicProperties { ContentType = "application/json", MessageId = job.SubmissionId.ToString(CultureInfo.InvariantCulture), Persistent = true };
        await channel.BasicPublishAsync(string.Empty, MessagingNames.GradingQueue, false, props, body, cancellationToken: ct);
    }

    public async Task PublishReceivedAsync(SubmissionReceivedEvent evt, CancellationToken ct)
    {
        var factory = new ConnectionFactory { HostName = _host, ClientProvidedName = $"Submission.Api-{StudentInfo.Mssv}" };
        await using var connection = await factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: ct);
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evt));
        var props = new BasicProperties { ContentType = "application/json", MessageId = evt.SubmissionId.ToString(CultureInfo.InvariantCulture), Type = nameof(SubmissionReceivedEvent), Persistent = true };
        await channel.BasicPublishAsync(MessagingNames.SubmissionEventsExchange, MessagingNames.SubmissionReceivedRoutingKey, false, props, body, cancellationToken: ct);
    }
}
