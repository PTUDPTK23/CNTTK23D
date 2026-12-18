using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

using var stopping = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stopping.Cancel(); };
var ct = stopping.Token;
var workerName = Environment.GetEnvironmentVariable("WORKER_NAME") ?? "W1";
var host = Environment.GetEnvironmentVariable("RabbitMQ__HostName")
    ?? Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost";
var queue = Environment.GetEnvironmentVariable("RabbitMQ__QueueName")
    ?? Environment.GetEnvironmentVariable("RabbitMq__QueueName") ?? MessagingNames.GradingQueue;
var delay = double.TryParse(Environment.GetEnvironmentVariable("GRADING_DELAY_SECONDS"),
    System.Globalization.CultureInfo.InvariantCulture, out var seconds)
    && double.IsFinite(seconds) && seconds >= 0 && seconds <= 86400 ? seconds : 2;
var total = 0;
var pt1 = Environment.GetEnvironmentVariable("PhaThu__PT1") == "true";

try
{
    var factory = new ConnectionFactory { HostName = host };
    await using var connection = await factory.CreateConnectionAsync(ct);
    await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
    await channel.QueueDeclareAsync(queue, durable: true, exclusive: false,
        autoDelete: false, arguments: null, cancellationToken: ct);
    await channel.BasicQosAsync(0, 1, false, ct);
    var consumer = new AsyncEventingBasicConsumer(channel);
    consumer.ReceivedAsync += async (_, ea) =>
    {
        try
        {
            GradingJobMessage? job;
            try { job = JsonSerializer.Deserialize<GradingJobMessage>(ea.Body.Span); }
            catch (JsonException)
            {
                Console.WriteLine($"[{workerName}] Bo thong diep khong hop le (JSON).");
                await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false, cancellationToken: ct);
                return;
            }
            if (pt1 && job is not null && string.IsNullOrWhiteSpace(job.AnswerText))
            {
                Console.WriteLine($"[{workerName}] Loi #{job.SubmissionId}: thieu answerText. Chua ACK (giu 40s de quan sat PT1).");
                await Task.Delay(TimeSpan.FromSeconds(40), ct);
                await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false, cancellationToken: ct);
                Console.WriteLine($"[{workerName}] Da loai #{job.SubmissionId} sau khi quan sat PT1.");
                return;
            }
            if (job is null || string.IsNullOrWhiteSpace(job.AnswerText) || string.IsNullOrWhiteSpace(job.StudentId)
                || job.Priority is < 1 or > 3)
            {
                Console.WriteLine($"[{workerName}] Bo thong diep khong hop le (du lieu).");
                await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false, cancellationToken: ct);
                return;
            }
            Console.WriteLine($"[{workerName}] Nhan #{job.SubmissionId} (priority={job.Priority}){(ea.Redelivered ? " GIAO LAI" : "")}, cham {delay}s...");
            var score = job.AnswerText.Length switch { >= 80 => 10, >= 40 => 8, >= 12 => 6, _ => 3 };
            await Task.Delay(TimeSpan.FromSeconds(delay), ct);
            Console.WriteLine($"[{workerName}] Da cham submission {job.SubmissionId}: score={score}, student={job.StudentId}, priority={job.Priority} (tong {++total})");
            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Khong ack viec dang cham: dong connection se giao lai cho worker khac.
        }
    };
    var consumerTag = await channel.BasicConsumeAsync(queue, autoAck: false, consumer: consumer, cancellationToken: ct);
    Console.WriteLine($"[{workerName}] Grading.Worker dang lang nghe {queue}. Nhan Ctrl+C de dung.");
    try { await Task.Delay(Timeout.InfiniteTimeSpan, ct); }
    catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
    await channel.BasicCancelAsync(consumerTag, noWait: false);
    Console.WriteLine($"[{workerName}] Da dung worker.");
}
catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
