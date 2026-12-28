using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch { return 1; }
}
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
var app = builder.Build();
var statuses = new ConcurrentDictionary<int, string>();
var nextId = StudentInfo.SubmissionIdBase;
app.MapHealthChecks("/health");
app.MapGet("/", () => Results.Ok(new { service = "Submission.Api", student = StudentInfo.Mssv, status = "running", machine = Environment.MachineName }));
app.MapPost("/api/submissions", async (SubmitAssignmentRequest request, IConfiguration config, CancellationToken ct) =>
{
    if (request.AssignmentId <= 0 || string.IsNullOrWhiteSpace(request.StudentId) || string.IsNullOrWhiteSpace(request.AnswerText))
        return Results.BadRequest(new { error = "Invalid submission payload" });
    var submissionId = Interlocked.Increment(ref nextId);
    statuses[submissionId] = "Processing";
    var job = new GradingJobMessage(submissionId, request.AssignmentId, request.StudentId.Trim(), request.AnswerText.Trim(), DateTimeOffset.UtcNow);
    var factory = new ConnectionFactory { HostName = config["RabbitMq:HostName"] ?? "localhost", ClientProvidedName = $"Submission.Api-{StudentInfo.Mssv}" };
    await using var connection = await factory.CreateConnectionAsync(ct);
    await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
    await channel.QueueDeclareAsync(queue: MessagingNames.GradingQueue, durable: true, exclusive: false, autoDelete: false, arguments: null, cancellationToken: ct);
    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(job));
    var props = new BasicProperties { ContentType = "application/json", MessageId = submissionId.ToString(CultureInfo.InvariantCulture), Type = nameof(GradingJobMessage), Persistent = true };
    await channel.BasicPublishAsync(exchange: string.Empty, routingKey: MessagingNames.GradingQueue, mandatory: false, basicProperties: props, body: body, cancellationToken: ct);
    return Results.Accepted($"/api/submissions/{submissionId}", new SubmissionAcceptedResponse(submissionId, "Processing", $"/api/submissions/{submissionId}"));
});
app.MapGet("/api/submissions/{submissionId:int}", (int submissionId) => statuses.TryGetValue(submissionId, out var status) ? Results.Ok(new SubmissionStatusResponse(submissionId, status)) : Results.NotFound());
app.Run();
return 0;
