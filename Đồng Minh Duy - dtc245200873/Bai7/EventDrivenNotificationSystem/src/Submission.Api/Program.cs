using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5200");
var nextSubmissionId = StudentInfo.SubmissionIdBase;
var app = builder.Build();

app.MapGet("/", () => Results.Ok(new { service = "Submission.Api", student = StudentInfo.Mssv, status = "running" }));
app.MapPost("/api/submissions", async (CreateSubmissionRequest request) =>
{
    var submissionId = Interlocked.Increment(ref nextSubmissionId);
    var message = new GradingJobMessage(submissionId, request.AssignmentId, request.StudentId, request.AnswerText);
    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
    var properties = new BasicProperties { ContentType = "application/json", Persistent = true };
    try
    {
        var factory = new ConnectionFactory
        {
            HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost",
            ClientProvidedName = $"Submission.Api-{StudentInfo.Mssv}"
        };
        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();
        await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false, autoDelete: false);
        await channel.BasicPublishAsync("", MessagingNames.GradingQueue, mandatory: false, basicProperties: properties, body: body);
        Console.WriteLine($"{StudentInfo.Tag} Da nop submission {submissionId}, status=Processing");
        return Results.Accepted($"/api/submissions/{submissionId}", new SubmissionAcceptedResponse(submissionId, "Processing"));
    }
    catch (Exception ex)
    {
        Console.WriteLine($"{StudentInfo.Tag} Khong gui duoc submission {submissionId}: RabbitMQ khong kha dung ({ex.Message})");
        return Results.Problem("RabbitMQ is unavailable; submission was not accepted.", statusCode: StatusCodes.Status500InternalServerError);
    }
});

app.Run();
