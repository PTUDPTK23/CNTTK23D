using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

// Grading.Worker: console noi ra RabbitMQ, KHONG mo cong. Cau hinh qua bien moi truong:
//   RabbitMq__HostName (mac dinh localhost), WORKER_NAME (W1), GRADING_DELAY_SECONDS (2)
var rabbitMqHostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost";
var workerName = Environment.GetEnvironmentVariable("WORKER_NAME") ?? "W1";
var delaySeconds = int.TryParse(Environment.GetEnvironmentVariable("GRADING_DELAY_SECONDS"), out var d) ? d : 2;
var graded = 0;

var factory = new ConnectionFactory { HostName = rabbitMqHostName };
await using var connection = await factory.CreateConnectionAsync($"Grading.Worker-{workerName}");
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true,
    exclusive: false, autoDelete: false, arguments: null);

// Loi nem ra trong ham xu ly: in ra de thay (thong diep chua ack -> nam o Unacked)
channel.CallbackExceptionAsync += (_, ea) =>
{
    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{workerName}] LOI khi xu ly thong diep, CHUA ack: " +
        $"{ea.Exception.GetType().Name}: {ea.Exception.Message}");
    return Task.CompletedTask;
};

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    var job = JsonSerializer.Deserialize<GradingJobMessage>(Encoding.UTF8.GetString(ea.Body.Span));
    if (job is null)
    {
        await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false);
        return;
    }

    var lai = ea.Redelivered ? " GIAO LAI," : "";
    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{workerName}] Nhan #{job.SubmissionId} (priority={job.Priority}){lai} cham {delaySeconds}s...");

    var score = Grade(job.AnswerText);
    await Task.Delay(TimeSpan.FromSeconds(delaySeconds));       // gia lap cham

    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{workerName}] Da cham submission {job.SubmissionId}: " +
        $"score={score}, student={job.StudentId}, priority={job.Priority} (tong {++graded})");
    // Cham XONG moi ack: worker sap truoc dong nay -> thong diep duoc giao lai
    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
};

await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer: consumer);
Console.WriteLine($"Grading.Worker {workerName} dang lang nghe hang doi {MessagingNames.GradingQueue}.");
Console.WriteLine("Nhan Ctrl+C de dung worker.");
await Task.Delay(Timeout.InfiniteTimeSpan);

// Cham gia lap theo do dai cau tra loi (giong Bai 5)
static int Grade(string answerText) => answerText.Trim().Length switch
{
    >= 80 => 10,
    >= 40 => 8,
    >= 12 => 6,
    _ => 3
};
