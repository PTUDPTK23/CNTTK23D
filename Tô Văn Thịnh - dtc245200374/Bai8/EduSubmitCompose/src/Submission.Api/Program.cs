using EduSubmit.Contracts;
using RabbitMQ.Client;
using System.Collections.Concurrent;
using System.Text.Json;

if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch { return 1; }
}
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
var app = builder.Build();
app.MapHealthChecks("/health");
var ids = new ConcurrentDictionary<int, string>();
var current = StudentInfo.SubmissionIdBase;
var factory = new ConnectionFactory
{
    HostName = builder.Configuration["RabbitMQ:HostName"] ?? "localhost",
    ClientProvidedName = $"Submission.Api-{StudentInfo.Mssv}"
};
app.MapGet("/", () => new { service = "Submission.Api", machine = Environment.MachineName, student = StudentInfo.Mssv, status = "running" });
app.MapGet("/api/submissions/{id:int}", (int id) =>
    ids.TryGetValue(id, out var status) ? Results.Ok(new SubmissionStatusResponse(id, status)) : Results.NotFound());
app.MapPost("/api/submissions", async (SubmitAssignmentRequest request, CancellationToken ct) =>
{
    if (request.AssignmentId < 1 || string.IsNullOrWhiteSpace(request.StudentId) || string.IsNullOrWhiteSpace(request.AnswerText))
        return Results.BadRequest();
    var id = Interlocked.Increment(ref current);
    var timestamp = DateTimeOffset.UtcNow;
    var job = new GradingJobMessage(id, request.AssignmentId, request.StudentId, request.AnswerText, timestamp);
    var received = new SubmissionReceivedEvent(id, job.AssignmentId, job.StudentId, timestamp);
    try
    {
        await using var connection = await factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true, true), ct);
        await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
        await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: ct);
        var props = new BasicProperties { ContentType = "application/json", Persistent = true, MessageId = id.ToString() };
        await channel.BasicPublishAsync("", MessagingNames.GradingQueue, mandatory: true, basicProperties: props,
            body: JsonSerializer.SerializeToUtf8Bytes(job), cancellationToken: ct);
        ids[id] = "Processing";
        await channel.BasicPublishAsync(MessagingNames.SubmissionEventsExchange, MessagingNames.SubmissionReceivedRoutingKey,
            mandatory: false, basicProperties: props, body: JsonSerializer.SerializeToUtf8Bytes(received), cancellationToken: ct);
        Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da nhan {id} | 202 Processing");
        var url = $"/api/submissions/{id}";
        return Results.Accepted(url, new SubmissionAcceptedResponse(id, "Processing", url));
    }
    catch (RabbitMQ.Client.Exceptions.BrokerUnreachableException ex)
    {
        app.Logger.LogError(ex, "RabbitMQ");
        ids[id] = "Failed";
        return Results.Problem("RabbitMQ chua san sang", statusCode: 503);
    }
});
app.Run();
return 0;
