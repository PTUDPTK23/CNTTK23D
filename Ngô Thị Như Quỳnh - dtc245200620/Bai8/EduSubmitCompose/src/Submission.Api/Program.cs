using System.Collections.Concurrent;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try
    {
        using var response = await probe.GetAsync("http://localhost:8080/health");
        return response.IsSuccessStatusCode ? 0 : 1;
    }
    catch (HttpRequestException) { return 1; }
    catch (OperationCanceledException) { return 1; }
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
var app = builder.Build();
app.MapHealthChecks("/health");
var pending = new ConcurrentDictionary<int, byte>();
var sequence = int.Parse(StudentInfo.Last4) * 100;

app.MapGet("/", () => Results.Ok($"Submission.Api (Bai 7) {StudentInfo.Tag} dang chay."));
app.MapGet("/api/submissions/{id:int}", (int id) => pending.ContainsKey(id)
    ? Results.Ok(new { submissionId = id, status = "Processing" })
    : Results.NotFound());

app.MapPost("/api/submissions", async (SubmissionRequest request) =>
{
    if (request.AssignmentId <= 0 || string.IsNullOrWhiteSpace(request.StudentId)
        || string.IsNullOrWhiteSpace(request.AnswerText))
        return Results.BadRequest(new { error = "Can assignmentId, studentId va answerText." });

    var id = Interlocked.Increment(ref sequence);
    var job = new GradingJob(id, request.AssignmentId, request.StudentId, request.AnswerText);
    var factory = new ConnectionFactory
    {
        HostName = app.Configuration["RabbitMQ:HostName"] ?? "127.0.0.1",
        ClientProvidedName = $"Submission.Api-{StudentInfo.Mssv}"
    };
    await using var connection = await factory.CreateConnectionAsync();
    await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true, true));
    await channel.QueueDeclareAsync(MessagingNames.GradingQueue, true, false, false);
    await channel.BasicPublishAsync("", MessagingNames.GradingQueue, true,
        new BasicProperties { Persistent = true, ContentType = "application/json" },
        JsonSerializer.SerializeToUtf8Bytes(job));
    pending[id] = 0;
    var statusUrl = $"/api/submissions/{id}";
    Console.WriteLine($"{StudentInfo.Tag} Da nhan submission {id}, da day job");
    return Results.Accepted(statusUrl, new { submissionId = id, status = "Processing", statusUrl });
});

app.Run(builder.Configuration["urls"] ?? "http://localhost:5200");

return 0;
