using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

// Ma nguon 6.12: console noi toi RabbitMQ, cham xong moi ack. Cau hinh bang bien moi truong.
var rabbitMqHostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost";
var workerName = Environment.GetEnvironmentVariable("WORKER_NAME") ?? "W1";
var delaySeconds = int.TryParse(Environment.GetEnvironmentVariable("GRADING_DELAY_SECONDS"), out var s) ? s : 2;
var graded = 0;

var factory = new ConnectionFactory { HostName = rabbitMqHostName };
await using var connection = await factory.CreateConnectionAsync($"Grading.Worker-{workerName}");
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false,
    autoDelete: false, arguments: null);
// Them so voi giao trinh: prefetch 1 de nhieu worker chia viec theo toc do that (Thi nghiem 3).
await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    GradingJobMessage? job;
    try { job = JsonSerializer.Deserialize<GradingJobMessage>(Encoding.UTF8.GetString(ea.Body.Span)); }
    catch (JsonException) { job = null; }
    if (job is null)
    {
        Log("Thong diep hong -> nack, requeue=false");
        await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false);
        return;
    }

    Log($"Nhan #{job.SubmissionId} (priority={job.Priority}){(ea.Redelivered ? " GIAO LAI" : "")}, cham {delaySeconds}s...");
    var score = Grade(job.AnswerText);
    await Task.Delay(TimeSpan.FromSeconds(delaySeconds));   // gia lap cham
    graded++;
    Log($"Da cham submission {job.SubmissionId}: score={score}, student={job.StudentId}, priority={job.Priority} (tong {graded})");
    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);   // cham XONG moi ack
};

await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer: consumer);
Log($"Grading.Worker dang lang nghe hang doi {MessagingNames.GradingQueue}. Nhan Ctrl+C de dung worker.");
await Task.Delay(Timeout.InfiniteTimeSpan);

void Log(string msg) => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{workerName}] {msg}");

static int Grade(string answerText) => answerText.Trim().Length switch
{
    >= 80 => 10,
    >= 40 => 8,
    >= 12 => 6,
    _ => 3
};
