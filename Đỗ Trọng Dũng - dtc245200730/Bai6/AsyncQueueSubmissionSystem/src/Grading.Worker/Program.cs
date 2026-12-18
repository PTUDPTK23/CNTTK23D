using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

Console.OutputEncoding = System.Text.Encoding.UTF8;
using var stopping = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    stopping.Cancel();
};

var name = Environment.GetEnvironmentVariable("WORKER_NAME") ?? "W1";
var delay = int.TryParse(Environment.GetEnvironmentVariable("GRADING_DELAY_SECONDS"), out var seconds) && seconds >= 0
    ? seconds
    : 2;

var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    VirtualHost = Environment.GetEnvironmentVariable("RabbitMQ__VirtualHost") ?? "/",
    ClientProvidedName = $"EduSubmit Grading.Worker {name}",
    AutomaticRecoveryEnabled = true
};
await using var connection = await factory.CreateConnectionAsync(stopping.Token);
await using var channel = await connection.CreateChannelAsync(cancellationToken: stopping.Token);
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false,
    autoDelete: false, cancellationToken: stopping.Token);
await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stopping.Token);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    GradingJobMessage? job;
    try
    {
        job = JsonSerializer.Deserialize<GradingJobMessage>(delivery.Body.Span);
    }
    catch (JsonException)
    {
        job = null;
    }

    if (job is null)
    {
        await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
        Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{name}] JSON hong -> nack, requeue=false.");
        return;
    }

    string redelivery = delivery.Redelivered ? " GIAO LAI" : "";
    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{name}] Nhan #{job.SubmissionId} (priority={job.Priority}){redelivery}, cham {delay}s...");

    if (job.AnswerText is null)
    {
        // PT1: giữ delivery chưa ack để thấy lỗi kiểm tra đầu vào trên trang Queues.
        Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{name}] Loi submission {job.SubmissionId}: thieu AnswerText, chua ack (PT1).");
        return;
    }

    try
    {
        await Task.Delay(TimeSpan.FromSeconds(delay), stopping.Token);
        int score = job.AnswerText.Length switch
        {
            >= 80 => 10,
            >= 40 => 8,
            >= 12 => 6,
            _ => 3
        };
        await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, stopping.Token);
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{name}] Da cham submission {job.SubmissionId}: score={score}, student={job.StudentId}, priority={job.Priority}");
    }
    catch (OperationCanceledException) when (stopping.IsCancellationRequested)
    {
        // Việc chưa ack trở lại Ready khi channel đóng.
    }
};

await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer: consumer,
    cancellationToken: stopping.Token);
Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{name}] Grading.Worker dang lang nghe {MessagingNames.GradingQueue}. Nhan Ctrl+C de dung.");

try
{
    await Task.Delay(Timeout.Infinite, stopping.Token);
}
catch (OperationCanceledException) when (stopping.IsCancellationRequested)
{
    await channel.CloseAsync();
}
