using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var rabbitMqHostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost";
var workerName = Environment.GetEnvironmentVariable("WORKER_NAME");
if (string.IsNullOrWhiteSpace(workerName))
{
    workerName = "W1";
}

var delaySeconds = int.TryParse(Environment.GetEnvironmentVariable("GRADING_DELAY_SECONDS"), out var parsedDelay) && parsedDelay > 0
    ? parsedDelay
    : 2;

var totalProcessed = 0;

var factory = new ConnectionFactory { HostName = rabbitMqHostName };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(
    queue: MessagingNames.GradingQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: new Dictionary<string, object?>
    {
        ["x-max-priority"] = MessagingNames.MaxPriority
    });
await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    GradingJobMessage? job;
    try
    {
        job = JsonSerializer.Deserialize<GradingJobMessage>(Encoding.UTF8.GetString(ea.Body.Span));
    }
    catch (JsonException)
    {
        Console.WriteLine($"[{Ts()}] [{workerName}] Thong diep JSON hong -> nack (requeue: false).");
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
        return;
    }

    if (job is null)
    {
        Console.WriteLine($"[{Ts()}] [{workerName}] Thong diep null -> nack (requeue: false).");
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
        return;
    }

    try
    {
        var priority = ea.BasicProperties.Priority;
        var redelivered = ea.Redelivered ? " GIAO LAI" : string.Empty;
        Console.WriteLine($"[{Ts()}] [{workerName}] Nhan #{job.SubmissionId} (priority={priority}){redelivered}, cham {delaySeconds}s...");

        var score = Grade(job.AnswerText);
        await Task.Delay(TimeSpan.FromSeconds(delaySeconds)); // giả lập chấm

        await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
        var total = Interlocked.Increment(ref totalProcessed);
        Console.WriteLine($"[{Ts()}] [{workerName}] Da cham submission {job.SubmissionId}: score={score}, student={job.StudentId}, priority={priority} (tong {total})");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[{Ts()}] [{workerName}] Loi khi cham submission {job.SubmissionId}: {ex.Message} -> nack (requeue: true).");
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
    }
};

await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer: consumer);
Console.WriteLine($"[{Ts()}] [{workerName}] Grading.Worker dang cho viec tu '{MessagingNames.GradingQueue}' tai {rabbitMqHostName} (delay={delaySeconds}s)...");
await Task.Delay(Timeout.InfiniteTimeSpan);

static string Ts() => DateTime.Now.ToString("HH:mm:ss");

static int Grade(string answerText) =>
    (answerText?.Trim().Length ?? 0) switch
    {
        >= 80 => 10,
        >= 40 => 8,
        >= 12 => 6,
        _ => 3
    };
