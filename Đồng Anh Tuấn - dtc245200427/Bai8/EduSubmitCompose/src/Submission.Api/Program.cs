using System.Collections.Concurrent;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

if (args.Contains("--health"))
{
    try
    {
        using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        var response = await probe.GetAsync("http://localhost:8080/health");
        Environment.Exit(response.IsSuccessStatusCode ? 0 : 1);
    }
    catch (HttpRequestException) { Environment.Exit(1); }
    catch (TaskCanceledException) { Environment.Exit(1); }
    return;
}
var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.WebHost.UseUrls(Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? "http://localhost:5200");
var factory = new ConnectionFactory { HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost" };
await using var connection = await factory.CreateConnectionAsync($"Submission.Api-{StudentInfo.Mssv}");
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false, autoDelete: false);
var submissions = new ConcurrentDictionary<int, SubmissionState>();
var nextSubmissionId = StudentInfo.SubmissionIdBase;
var app = builder.Build();
app.MapGet("/health", () => Results.Text("Healthy"));

app.MapGet("/", () => Results.Ok(new { service = "Submission.Api", student = StudentInfo.Mssv }));
app.MapPost("/api/submissions", async (CreateSubmissionRequest request) =>
{
    if (request.AssignmentId <= 0 || string.IsNullOrWhiteSpace(request.AnswerText))
        return Results.BadRequest(new { error = "AssignmentId and AnswerText are required." });

    var submissionId = Interlocked.Increment(ref nextSubmissionId) - 1;
    var job = new GradingJobMessage(submissionId, request.AssignmentId, StudentInfo.Mssv, request.AnswerText);
    submissions[submissionId] = new SubmissionState(submissionId, request.AssignmentId, StudentInfo.Mssv, "Processing", DateTimeOffset.UtcNow);
    var body = JsonSerializer.SerializeToUtf8Bytes(job);
    var properties = new BasicProperties { ContentType = "application/json", MessageId = $"submission-{submissionId}", Persistent = true };
    await channel.BasicPublishAsync("", MessagingNames.GradingQueue, mandatory: false, properties, body);
    Console.WriteLine($"{StudentInfo.Tag} Da nop submission {submissionId}, status=Processing");
    return Results.Accepted($"/api/submissions/{submissionId}", new SubmissionAcceptedResponse(submissionId, request.AssignmentId, StudentInfo.Mssv, "Processing"));
});
app.MapGet("/api/submissions/{submissionId:int}", (int submissionId) =>
    submissions.TryGetValue(submissionId, out var state) ? Results.Ok(state) : Results.NotFound());
app.Run();

public sealed record CreateSubmissionRequest(int AssignmentId, string AnswerText);
public sealed record SubmissionAcceptedResponse(int SubmissionId, int AssignmentId, string StudentId, string Status);
public sealed record SubmissionState(int SubmissionId, int AssignmentId, string StudentId, string Status, DateTimeOffset SubmittedAt);
