using System.Net.Http.Json;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

string name = Environment.GetEnvironmentVariable("WORKER_NAME") ?? "W1";
int delay = int.TryParse(Environment.GetEnvironmentVariable("GRADING_DELAY_SECONDS"), out int n)
    && n is >= 1 and <= 300 ? n : 2;
bool reproduce = bool.TryParse(Environment.GetEnvironmentVariable("Lab__ReproduceFailures"), out var lab) && lab;
var api = Environment.GetEnvironmentVariable("API_BASE_URL");
var key = Environment.GetEnvironmentVariable("RESULT_KEY");
using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
if (!string.IsNullOrWhiteSpace(api))
{
    if (string.IsNullOrWhiteSpace(key)) throw new InvalidOperationException("Can RESULT_KEY cho callback.");
    http.BaseAddress = new Uri(api);
    http.DefaultRequestHeaders.Add("X-Result-Key", key);
}

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost",
    AutomaticRecoveryEnabled = true,
    NetworkRecoveryInterval = TimeSpan.FromSeconds(5)
};
await using var connection = await factory.CreateConnectionAsync($"Grading.Worker.{name}", stop.Token);
await using var channel = await connection.CreateChannelAsync(cancellationToken: stop.Token);
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, true, false, false);
await channel.BasicQosAsync(0, 1, false);
int done = 0;
void Log(string line) => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{name}] {line}");
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    GradingJobMessage? job;
    try { job = JsonSerializer.Deserialize<GradingJobMessage>(ea.Body.Span); }
    catch (JsonException) { job = null; }

    if (job is null || job.SubmissionId <= 0 || job.AssignmentId < 1 ||
        string.IsNullOrWhiteSpace(job.StudentId) || job.Priority is < 1 or > 3 ||
        string.IsNullOrWhiteSpace(job.AnswerText))
    {
        if (reproduce && job is { AnswerText: null })
        {
            // PT1 isolates the effect of a failed handler that never acknowledges.
            Log($"Loi #{job.SubmissionId}: thieu answerText, chua ack (PT1)");
            return;
        }
        await channel.BasicNackAsync(ea.DeliveryTag, false, false);
        Log("Du lieu khong hop le -> nack requeue=false");
        return;
    }

    var flag = ea.Redelivered ? " GIAO LAI" : "";
    Log($"Nhan #{job.SubmissionId} (priority={job.Priority}){flag}, cham {delay}s...");
    try
    {
        await Task.Delay(TimeSpan.FromSeconds(delay), stop.Token);
        int score = job.AnswerText.Trim().Length switch { >= 80 => 10, >= 40 => 8, >= 12 => 6, _ => 3 };
        if (http.BaseAddress != null)
        {
            using var response = await http.PutAsJsonAsync($"/api/submissions/{job.SubmissionId}/result",
                new GradeResult(score, name), stop.Token);
            response.EnsureSuccessStatusCode();
        }
        await channel.BasicAckAsync(ea.DeliveryTag, false);
        Log($"Da cham submission {job.SubmissionId}: score={score}, student={job.StudentId}, priority={job.Priority} -> ack ({++done})");
    }
    catch (OperationCanceledException) when (stop.IsCancellationRequested) { /* Close requeues the delivery. */ }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
    {
        Log($"Khong gui duoc ket qua #{job.SubmissionId}: {ex.Message}. Thu lai sau 5s.");
        await Task.Delay(TimeSpan.FromSeconds(5), stop.Token);
        await channel.BasicNackAsync(ea.DeliveryTag, false, true);
    }
};
await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer);
Log($"Lang nghe {MessagingNames.GradingQueue}, prefetch=1");
try { await Task.Delay(Timeout.Infinite, stop.Token); }
catch (OperationCanceledException) when (stop.IsCancellationRequested) { Log($"Dung, da cham {done} bai."); }
