using System.Net.Http.Json;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using static EduSubmit.Contracts.StudentInfo;
using static EduSubmit.Contracts.MessagingNames;

// Chạy riêng thay cho Notification.Api và Grading.Worker, không chạy song song.
const string address = "http://localhost:5300";
if (args is ["listen"])
{
    var builder = WebApplication.CreateBuilder();
    builder.Logging.ClearProviders();
    var app = builder.Build();
    app.MapPost("/notify", (SubmissionGradedEvent item) =>
    {
        Log($"POST /notify submission={item.SubmissionId} score={item.Score}");
        return Results.Ok();
    });
    Log("REST dang nghe POST http://localhost:5300/notify");
    await app.RunAsync(address);
    return 0;
}
if (args is not ["once"])
{
    Log("Dung listen de nhan POST, once de cham mot job cua bai thu.");
    return 2;
}

var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"RestComparison-{Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(GradingQueue, true, false, false);
var delivery = await channel.BasicGetAsync(GradingQueue, autoAck: false);
if (delivery == null)
{
    Log("Queue trong. Gui ca 3 truoc.");
    return 2;
}

GradingJobMessage? job;
try { job = JsonSerializer.Deserialize<GradingJobMessage>(delivery.Body.Span); }
catch (JsonException) { job = null; }
if (job is null || string.IsNullOrWhiteSpace(job.AnswerText))
{
    await channel.BasicNackAsync(delivery.DeliveryTag, false, false);
    return 2;
}

Log($"Nhan {job.SubmissionId} redelivered={delivery.Redelivered}");
await Task.Delay(2000);
int score = job.AnswerText.Trim().Length switch { >= 80 => 10, >= 40 => 8, >= 12 => 6, _ => 3 };
var item = new SubmissionGradedEvent(job.SubmissionId, job.AssignmentId, job.StudentId,
    score, "Graded", DateTimeOffset.UtcNow);
using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
try
{
    using var response = await http.PostAsJsonAsync(address + "/notify", item);
    response.EnsureSuccessStatusCode();
    await channel.BasicAckAsync(delivery.DeliveryTag, false);
    Log($"POST /notify -> {(int)response.StatusCode}, ack {job.SubmissionId}");
    return 0;
}
catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
{
    await channel.BasicNackAsync(delivery.DeliveryTag, false, true);
    Log($"POST /notify -> {ex.GetType().Name}, nack requeue=true");
    return 1;
}
