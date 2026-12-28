using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

Console.OutputEncoding = System.Text.Encoding.UTF8;
var name = Environment.GetEnvironmentVariable("WORKER_NAME") ?? "W1";
var delay = int.TryParse(Environment.GetEnvironmentVariable("GRADING_DELAY_SECONDS"), out var seconds)
    && seconds is >= 1 and <= 120 ? seconds : 2;
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost",
    AutomaticRecoveryEnabled = true
};
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
await using var connection = await factory.CreateConnectionAsync($"Grading.Worker-{name}", stop.Token);
await using var channel = await connection.CreateChannelAsync(cancellationToken: stop.Token);
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false, autoDelete: false,
    cancellationToken: stop.Token);
await channel.BasicQosAsync(0, 1, false, stop.Token);
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    GradingJobMessage? job;
    try { job = JsonSerializer.Deserialize<GradingJobMessage>(delivery.Body.Span); }
    catch (JsonException) { job = null; }
    if (job is null)
    {
        await channel.BasicNackAsync(delivery.DeliveryTag, false, requeue: false);
        return;
    }

    var replay = delivery.Redelivered ? " GIAO LAI" : "";
    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{name}] Nhận #{job.SubmissionId}{replay}, priority={job.Priority}, chấm {delay}s");
    if (string.IsNullOrWhiteSpace(job.AnswerText))
    {
        Console.WriteLine($"[{name}] Lỗi bài #{job.SubmissionId}: thiếu answerText. Giữ Unacked để quan sát PT1.");
        return;
    }

    try
    {
        await Task.Delay(TimeSpan.FromSeconds(delay), stop.Token);
        var score = job.AnswerText.Trim().Length switch { >= 80 => 10, >= 40 => 8, >= 12 => 6, _ => 3 };
        await channel.BasicAckAsync(delivery.DeliveryTag, false, stop.Token);
        Console.WriteLine($"[{name}] Đã chấm #{job.SubmissionId}: score={score}, student={job.StudentId}, priority={job.Priority} -> ack");
    }
    catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
};
await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer, stop.Token);
Console.WriteLine($"Grading.Worker [{name}] đang nghe {MessagingNames.GradingQueue} (prefetch=1)");
try { await Task.Delay(Timeout.Infinite, stop.Token); }
catch (OperationCanceledException) when (stop.IsCancellationRequested) { }