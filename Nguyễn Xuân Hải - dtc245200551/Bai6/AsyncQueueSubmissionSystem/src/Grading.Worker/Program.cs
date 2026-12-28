using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var host = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
var name = Environment.GetEnvironmentVariable("WORKER_NAME") ?? "W1";
var delay = int.TryParse(Environment.GetEnvironmentVariable("GRADING_DELAY_SECONDS"), out var seconds)
    ? Math.Clamp(seconds, 1, 120) : 2;
var queue = Environment.GetEnvironmentVariable("GRADING_QUEUE") ?? MessagingNames.GradingQueue;
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
var factory = new ConnectionFactory { HostName = host, AutomaticRecoveryEnabled = true,
    NetworkRecoveryInterval = TimeSpan.FromSeconds(10), ClientProvidedName = $"Grading-{name}" };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false, arguments: null);
await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false);
var consumer = new AsyncEventingBasicConsumer(channel);
int count = 0;
consumer.ReceivedAsync += async (_, ea) =>
{
    GradingJobMessage? job;
    try
    {
        job = JsonSerializer.Deserialize<GradingJobMessage>(ea.Body.Span);
        if (job is null || string.IsNullOrWhiteSpace(job.AnswerText) ||
            string.IsNullOrWhiteSpace(job.StudentId) || job.Priority is < 1 or > 3)
            throw new JsonException("Du lieu sai.");
    }
    catch (JsonException)
    {
        Console.WriteLine($"[{name}] Thong diep hong -> nack, requeue=false.");
        await channel.BasicNackAsync(ea.DeliveryTag, false, false);
        return;
    }
    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{name}] Nhan #{job.SubmissionId} (priority={job.Priority}){(ea.Redelivered ? " GIAO LAI" : "")}, cham {delay}s...");
    try
    {
        await Task.Delay(TimeSpan.FromSeconds(delay), stop.Token);
        stop.Token.ThrowIfCancellationRequested();
        var score = Grade(job.AnswerText);
        await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{name}] Da cham submission {job.SubmissionId}: score={score}, student={job.StudentId}, priority={job.Priority} (tong {Interlocked.Increment(ref count)}) -> ACK");
    }
    catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
    catch (Exception ex)
    {
        Console.WriteLine($"[{name}] Loi cham: {ex.Message}");
        if (channel.IsOpen) await channel.BasicNackAsync(ea.DeliveryTag, false, true);
    }
};
await channel.BasicConsumeAsync(queue, autoAck: false, consumer: consumer);
Console.WriteLine($"Grading.Worker [{name}] dang lang nghe hang doi {queue}. Nhan Ctrl+C de dung.");
try { await Task.Delay(Timeout.Infinite, stop.Token); }
catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
Console.WriteLine($"[{name}] Dung worker: da cham {count} bai.");

static int Grade(string answer) => answer.Length switch { >= 80 => 10, >= 40 => 8, >= 12 => 6, _ => 3 };
