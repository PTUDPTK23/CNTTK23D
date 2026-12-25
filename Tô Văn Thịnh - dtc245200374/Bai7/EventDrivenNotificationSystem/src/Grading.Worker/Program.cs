using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var hostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost";
var workerName = Environment.GetEnvironmentVariable("Worker__Name") ?? $"Grading.Worker-{StudentInfo.Mssv}";
var gradingDelay = int.TryParse(Environment.GetEnvironmentVariable("Worker__DelaySeconds"), out var seconds) && seconds > 0
    ? TimeSpan.FromSeconds(seconds)
    : TimeSpan.FromSeconds(2);
using var shutdown = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    shutdown.Cancel();
};

var port = int.TryParse(Environment.GetEnvironmentVariable("RabbitMq__Port"), out var configuredPort) ? configuredPort : 5672;
var factory = new ConnectionFactory { HostName = hostName, Port = port };
await using var connection = await factory.CreateConnectionAsync(workerName, shutdown.Token);
await using var channel = await connection.CreateChannelAsync(cancellationToken: shutdown.Token);
await channel.QueueDeclareAsync(
    queue: MessagingNames.GradingQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null,
    cancellationToken: shutdown.Token);
await channel.ExchangeDeclareAsync(
    exchange: MessagingNames.SubmissionEventsExchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false,
    arguments: null,
    cancellationToken: shutdown.Token);

await channel.BasicQosAsync(0, prefetchCount: 1, global: false, cancellationToken: shutdown.Token);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    try
    {
        GradingJobMessage? job;
        try
        {
            job = JsonSerializer.Deserialize<GradingJobMessage>(delivery.Body.Span);
            if (job is null)
            {
                throw new JsonException("Missing grading job.");
            }
        }
        catch (JsonException exception)
        {
            await channel.BasicNackAsync(
                delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken: shutdown.Token);
            Console.Error.WriteLine($"[{workerName}] Tu choi thong diep hong: {exception.Message}");
            return;
        }

        if (string.IsNullOrWhiteSpace(job.AnswerText))
        {
            if (delivery.Redelivered)
            {
                await channel.BasicNackAsync(
                    delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken: shutdown.Token);
                Console.Error.WriteLine($"[{workerName}] Submission {job.SubmissionId} thieu answerText khi giao lai -> nack.");
            }
            else
            {
                Console.Error.WriteLine($"[{workerName}] Submission {job.SubmissionId} thieu answerText -> chua ack.");
            }

            return;
        }

        var redelivery = delivery.Redelivered ? " (GIAO LAI)" : "";
        Console.WriteLine($"[{workerName}] Nhan submission {job.SubmissionId}, priority={job.Priority}{redelivery}.");
        var score = Grade(job.AnswerText);
        await Task.Delay(gradingDelay, shutdown.Token);

        var gradedEvent = new SubmissionGradedEvent(
            job.SubmissionId,
            job.AssignmentId,
            job.StudentId,
            score,
            "Graded",
            DateTimeOffset.UtcNow);
        await channel.BasicPublishAsync(
            exchange: MessagingNames.SubmissionEventsExchange,
            routingKey: MessagingNames.SubmissionGradedRoutingKey,
            mandatory: false,
            basicProperties: new BasicProperties
            {
                ContentType = "application/json",
                MessageId = job.SubmissionId.ToString(),
                Type = MessagingNames.SubmissionGradedRoutingKey,
                Persistent = true
            },
            body: JsonSerializer.SerializeToUtf8Bytes(gradedEvent),
            cancellationToken: shutdown.Token);

        await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: shutdown.Token);
        Console.WriteLine($"[{DateTimeOffset.Now:HH:mm:ss.fff}] [{workerName}] Da cham submission {job.SubmissionId}: score={score}. Da phat event {MessagingNames.SubmissionGradedRoutingKey}.");
    }
    catch (OperationCanceledException) when (shutdown.IsCancellationRequested)
    {
        // Closing the channel releases the unacknowledged submission back to RabbitMQ.
    }
};

try
{
    await channel.BasicConsumeAsync(
        MessagingNames.GradingQueue, autoAck: false, consumer: consumer, cancellationToken: shutdown.Token);
    Console.WriteLine($"[{workerName}] Dang lang nghe {MessagingNames.GradingQueue}.");
    Console.WriteLine("Nhan Ctrl+C de dung worker.");
    await Task.Delay(Timeout.InfiniteTimeSpan, shutdown.Token);
}
catch (OperationCanceledException) when (shutdown.IsCancellationRequested)
{
}

static int Grade(string answer) => answer.Trim().Length switch
{
    >= 80 => 10,
    >= 40 => 8,
    >= 12 => 6,
    _ => 3
};
