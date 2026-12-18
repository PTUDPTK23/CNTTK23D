using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

using var stopping = new CancellationTokenSource();
var ct = stopping.Token;
Console.CancelKeyPress += (_, args) =>
{
    args.Cancel = true;
    stopping.Cancel();
};

var hostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost";
var workerName = Environment.GetEnvironmentVariable("Worker__Name") ?? "W1";
var factory = new ConnectionFactory { HostName = hostName };
await using var connection = await factory.CreateConnectionAsync(workerName, ct);
await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);

await channel.QueueDeclareAsync(
    queue: MessagingNames.GradingQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null,
    cancellationToken: ct);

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
        await channel.BasicNackAsync(
            delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken: ct);
        Console.WriteLine($"Thong diep hong (tag {delivery.DeliveryTag}): NACK requeue=false.");
        return;
    }

    var score = Grade(job.AnswerText);
    Console.WriteLine($"[{workerName}] Nhan #{job.SubmissionId} (priority={job.Priority}), cham 2s...");
    await Task.Delay(TimeSpan.FromSeconds(2), ct);
    Console.WriteLine($"[{workerName}] Da cham submission {job.SubmissionId}: score={score}, student={job.StudentId}");
    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: ct);
};

await channel.BasicConsumeAsync(
    queue: MessagingNames.GradingQueue,
    autoAck: false,
    consumer: consumer,
    cancellationToken: ct);

Console.WriteLine($"Grading.Worker dang lang nghe hang doi {MessagingNames.GradingQueue}.");
Console.WriteLine("Nhan Ctrl+C de dung worker.");

try
{
    await Task.Delay(Timeout.InfiniteTimeSpan, ct);
}
catch (OperationCanceledException) when (ct.IsCancellationRequested)
{
    Console.WriteLine("Grading.Worker da dung.");
}

static int Grade(string answerText) => answerText.Length switch
{
    >= 80 => 10,
    >= 40 => 8,
    >= 12 => 6,
    _ => 3
};
