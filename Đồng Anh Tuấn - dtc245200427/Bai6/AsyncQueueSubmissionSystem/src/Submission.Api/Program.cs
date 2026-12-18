using System.Collections.Concurrent;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();
var app = builder.Build();

app.MapPost("/api/submissions", async (SubmitAssignmentRequest request, SubmissionStore store,
    RabbitMqPublisher publisher, CancellationToken ct) =>
{
    if (request.AssignmentId <= 0 || string.IsNullOrWhiteSpace(request.StudentId) || request.AnswerText is null)
        return Results.BadRequest();

    int id = store.CreateProcessingSubmission();
    var job = new GradingJobMessage(id, request.AssignmentId, request.StudentId,
        request.AnswerText, DateTimeOffset.UtcNow);
    try
    {
        await publisher.PublishAsync(job, ct);
    }
    catch (Exception error) when (error is not OperationCanceledException)
    {
        store.Remove(id);
        app.Logger.LogError(error, "Cannot publish submission {Id}", id);
        return Results.StatusCode(503);
    }

    var url = $"/api/submissions/{id}";
    return Results.Accepted(url, new SubmissionAcceptedResponse(id, "Processing", url));
});

app.MapGet("/api/submissions/{submissionId:int}", (int submissionId, SubmissionStore store) =>
    store.GetStatus(submissionId) is { } status
        ? Results.Ok(new SubmissionStatusResponse(submissionId, status))
        : Results.NotFound());

app.Run();

public sealed class SubmissionStore
{
    private readonly ConcurrentDictionary<int, string> statuses = new();
    private int lastId = 1000;

    public int CreateProcessingSubmission()
    {
        int id = Interlocked.Increment(ref lastId);
        statuses[id] = "Processing";
        return id;
    }

    public string? GetStatus(int id) => statuses.GetValueOrDefault(id);
    public void Remove(int id) => statuses.TryRemove(id, out _);
}

public sealed class RabbitMqPublisher(IConfiguration configuration)
{
    private readonly string hostName = configuration["RabbitMq:HostName"] ?? "localhost";

    public async Task PublishAsync(GradingJobMessage job, CancellationToken ct)
    {
        var factory = new ConnectionFactory { HostName = hostName };
        await using var connection = await factory.CreateConnectionAsync("Submission.Api", ct);
        var options = new CreateChannelOptions(publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);
        await using var channel = await connection.CreateChannelAsync(options, ct);
        await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true,
            exclusive: false, autoDelete: false, cancellationToken: ct);
        var properties = new BasicProperties
        {
            ContentType = "application/json",
            MessageId = job.SubmissionId.ToString(),
            Persistent = true
        };
        await channel.BasicPublishAsync(string.Empty, MessagingNames.GradingQueue,
            mandatory: true, properties, JsonSerializer.SerializeToUtf8Bytes(job), ct);
    }
}
