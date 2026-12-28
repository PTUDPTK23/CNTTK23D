using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<SubmissionPublisher>();
var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { student = StudentInfo.Mssv, status = "alive" }));
app.MapGet("/", () => $"Submission.Api (Bai 7) {StudentInfo.Tag} dang chay.");
app.MapPost("/api/submissions", async (SubmitAssignmentRequest? request, SubmissionStore store,
    SubmissionPublisher publisher, CancellationToken ct) =>
{
    if (request is null || string.IsNullOrWhiteSpace(request.StudentId) || string.IsNullOrWhiteSpace(request.AnswerText))
        return Results.BadRequest(new { error = "studentId va answerText la bat buoc." });
    var id = store.Create();
    var now = DateTimeOffset.UtcNow;
    try
    {
        await publisher.PublishAsync(new GradingJobMessage(id, request.AssignmentId, request.StudentId, request.AnswerText, now),
            new SubmissionReceivedEvent(id, request.AssignmentId, request.StudentId, now), ct);
    }
    catch (BrokerUnreachableException)
    {
        store.Remove(id);
        return Results.Problem("Khong ket noi duoc RabbitMQ.", statusCode: 503);
    }
    app.Logger.LogInformation("{Tag} Nhan bai {Id}, da day job vao hang doi", StudentInfo.Tag, id);
    var url = $"/api/submissions/{id}";
    return Results.Accepted(url, new SubmissionAcceptedResponse(id, "Processing", url));
});
app.MapGet("/api/submissions/{id:int}", (int id, SubmissionStore store) =>
    store.Exists(id) ? Results.Ok(new SubmissionStatusResponse(id, "Processing")) : Results.NotFound());
app.Run(Environment.GetEnvironmentVariable("ASPNETCORE_URLS") is null ? "http://localhost:5200" : null);

public sealed class SubmissionStore
{
    private int _next = StudentInfo.SubmissionIdBase;
    private readonly ConcurrentDictionary<int, byte> _ids = new();
    public int Create() { var id = Interlocked.Increment(ref _next); _ids[id] = 0; return id; }
    public bool Exists(int id) => _ids.ContainsKey(id);
    public void Remove(int id) => _ids.TryRemove(id, out _);
}

public sealed class SubmissionPublisher(IConfiguration configuration)
{
    public async Task PublishAsync(GradingJobMessage job, SubmissionReceivedEvent received, CancellationToken ct)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMq:HostName"] ?? "localhost",
            ClientProvidedName = $"Submission.Api-{StudentInfo.Mssv}"
        };
        await using var connection = await factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false,
            autoDelete: false, cancellationToken: ct);
        await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic,
            durable: true, autoDelete: false, cancellationToken: ct);
        var props = new BasicProperties { ContentType = "application/json", MessageId = job.SubmissionId.ToString(), Persistent = true };
        await channel.BasicPublishAsync("", MessagingNames.GradingQueue, false, props,
            Encoding.UTF8.GetBytes(JsonSerializer.Serialize(job)), ct);
        props.Type = MessagingNames.SubmissionReceivedRoutingKey;
        await channel.BasicPublishAsync(MessagingNames.SubmissionEventsExchange, MessagingNames.SubmissionReceivedRoutingKey,
            false, props, Encoding.UTF8.GetBytes(JsonSerializer.Serialize(received)), ct);
    }
}

