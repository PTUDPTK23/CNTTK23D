using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var submissions = new ConcurrentDictionary<int, string>();
var nextId = 1000;
var factory = new ConnectionFactory { HostName = builder.Configuration["RabbitMq:HostName"] ?? "localhost" };

app.MapGet("/", () => "EduSubmit queue API");
app.MapPost("/api/submissions", async (SubmitAssignmentRequest request, CancellationToken ct) =>
{
    if (request.AssignmentId <= 0 || string.IsNullOrWhiteSpace(request.StudentId)
        || request.Priority is < 1 or > 3
        || (builder.Configuration.GetValue<bool>("ValidateAnswerText") && string.IsNullOrWhiteSpace(request.AnswerText)))
        return Results.BadRequest(new { error = "Du lieu nop bai khong hop le." });

    var id = Interlocked.Increment(ref nextId);
    var job = new GradingJobMessage(id, request.AssignmentId, request.StudentId, request.AnswerText,
        DateTimeOffset.UtcNow, request.Priority);
    try
    {
        await using var connection = await factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true, true), ct);
        await channel.QueueDeclareAsync(MessagingNames.GradingQueue, true, false, false, cancellationToken: ct);
        var body = JsonSerializer.SerializeToUtf8Bytes(job);
        var properties = new BasicProperties { ContentType = "application/json", Persistent = true, MessageId = id.ToString() };
        await channel.BasicPublishAsync(string.Empty, MessagingNames.GradingQueue, true, properties, body, ct);
        submissions[id] = "Processing";
        app.Logger.LogInformation("Published submission {Id}, priority={Priority}", id, job.Priority);
        var url = $"/api/submissions/{id}";
        return Results.Accepted(url, new SubmissionAcceptedResponse(id, "Processing", url));
    }
    catch (RabbitMQ.Client.Exceptions.BrokerUnreachableException ex)
    {
        app.Logger.LogError(ex, "BrokerUnreachableException");
        return Results.Problem(statusCode: 500, detail: "BrokerUnreachableException: " + ex.Message);
    }
});
app.MapGet("/api/submissions/{id:int}", (int id) =>
    submissions.TryGetValue(id, out var status)
        ? Results.Ok(new SubmissionStatusResponse(id, status))
        : Results.NotFound());

app.MapPost("/api/submissions/sync-demo", async (SubmitAssignmentRequest request, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.AnswerText))
        return Results.BadRequest();
    var sw = Stopwatch.StartNew();
    await Task.Delay(2000, ct);
    var score = request.AnswerText.Length switch { >= 80 => 10, >= 40 => 8, >= 12 => 6, _ => 3 };
    return Results.Ok(new { status = "Graded", score, elapsedMs = sw.ElapsedMilliseconds });
});
app.Run();
