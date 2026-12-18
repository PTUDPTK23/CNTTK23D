using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<GradingPublisher>();
var app = builder.Build();

app.MapPost("/api/submissions", async (SubmitAssignmentRequest request, SubmissionStore store,
    GradingPublisher publisher, CancellationToken ct) =>
{
    var id = store.Create();
    await publisher.PublishAsync(new GradingJobMessage(id, request.AssignmentId,
        request.StudentId, request.AnswerText, DateTimeOffset.UtcNow), ct);
    var url = $"/api/submissions/{id}";
    return Results.Accepted(url, new SubmissionAcceptedResponse(id, "Processing", url));
});

app.MapGet("/api/submissions/{id:int}", (int id, SubmissionStore store) =>
    store.Get(id) is { } status ? Results.Ok(status) : Results.NotFound());

app.Run();

public sealed class SubmissionStore
{
    private readonly ConcurrentDictionary<int, SubmissionStatusResponse> _items = new();
    private int _nextId;
    public int Create()
    {
        var id = Interlocked.Increment(ref _nextId);
        _items[id] = new SubmissionStatusResponse(id, "Processing");
        return id;
    }
    public SubmissionStatusResponse? Get(int id) => _items.GetValueOrDefault(id);
}

public sealed class GradingPublisher
{
    private readonly ConnectionFactory _factory;
    public GradingPublisher(IConfiguration config) => _factory = new ConnectionFactory
    {
        HostName = config["RabbitMQ:HostName"] ?? "localhost",
        Port = config.GetValue("RabbitMQ:Port", 5672),
        UserName = config["RabbitMQ:UserName"] ?? "guest",
        Password = config["RabbitMQ:Password"] ?? "guest",
        AutomaticRecoveryEnabled = true
    };

    public async Task PublishAsync(GradingJobMessage job, CancellationToken ct)
    {
        await using var connection = await _factory.CreateConnectionAsync(cancellationToken: ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true,
            exclusive: false, autoDelete: false, arguments: null, cancellationToken: ct);
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(job));
        var properties = new BasicProperties { ContentType = "application/json", Persistent = true,
            MessageId = job.SubmissionId.ToString() };
        await channel.BasicPublishAsync("", MessagingNames.GradingQueue, mandatory: true,
            basicProperties: properties, body: body, cancellationToken: ct);
        Console.WriteLine($"Đã đưa submission {job.SubmissionId} vào {MessagingNames.GradingQueue}");
    }
}
