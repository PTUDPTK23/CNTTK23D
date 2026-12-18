using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var hostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost";
var workerName = Environment.GetEnvironmentVariable("Worker__Name") ?? "Grading.Worker";
using var shutdown = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    shutdown.Cancel();
};

var factory = new ConnectionFactory { HostName = hostName };
await using var connection = await factory.CreateConnectionAsync(workerName, shutdown.Token);
await using var channel = await connection.CreateChannelAsync(cancellationToken: shutdown.Token);
await channel.QueueDeclareAsync(
    queue: MessagingNames.GradingQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null,
    cancellationToken: shutdown.Token);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    try
    {
        GradingJobMessage? job;
        try
        {
            job = JsonSerializer.Deserialize<GradingJobMessage>(delivery.Body.Span);
            if (job is null || string.IsNullOrWhiteSpace(job.AnswerText))
            {
                throw new JsonException("Missing grading job or answer.");
            }
        }
        catch (JsonException exception)
        {
            await channel.BasicNackAsync(
                delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken: shutdown.Token);
            Console.Error.WriteLine($"[{workerName}] Tu choi thong diep hong: {exception.Message}");
            return;
        }

        var score = Grade(job.AnswerText);
        await Task.Delay(TimeSpan.FromSeconds(2), shutdown.Token);
        await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: shutdown.Token);
        Console.WriteLine($"[{DateTimeOffset.Now:HH:mm:ss.fff}] [{workerName}] Da cham submission {job.SubmissionId}: score={score}, student={job.StudentId}");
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
