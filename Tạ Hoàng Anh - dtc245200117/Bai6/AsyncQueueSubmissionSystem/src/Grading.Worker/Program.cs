using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName");
if (string.IsNullOrWhiteSpace(hostName))
{
    hostName = "localhost";
}

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

var factory = new ConnectionFactory
{
    HostName = hostName
};

await using var connection = await factory.CreateConnectionAsync(cts.Token);
await using var channel = await connection.CreateChannelAsync(cancellationToken: cts.Token);

await channel.QueueDeclareAsync(
    queue: MessagingNames.GradingQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null,
    cancellationToken: cts.Token);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    GradingJobMessage? job = null;
    try
    {
        job = JsonSerializer.Deserialize<GradingJobMessage>(ea.Body.Span);
    }
    catch (JsonException)
    {
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: cts.Token);
        return;
    }

    if (job is null ||
        job.SubmissionId <= 0 ||
        job.AssignmentId <= 0 ||
        string.IsNullOrWhiteSpace(job.StudentId) ||
        string.IsNullOrWhiteSpace(job.AnswerText))
    {
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: cts.Token);
        return;
    }

    var trimmedLength = job.AnswerText.Trim().Length;
    var score = trimmedLength switch
    {
        >= 80 => 10,
        >= 40 => 8,
        >= 12 => 6,
        _ => 3
    };

    try
    {
        await Task.Delay(TimeSpan.FromSeconds(2), cts.Token);
    }
    catch (OperationCanceledException) when (cts.IsCancellationRequested)
    {
        return;
    }

    Console.WriteLine(
        $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss}] Da cham submission {job.SubmissionId}: score={score}, student={job.StudentId}");

    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: cts.Token);
};

await channel.BasicConsumeAsync(
    queue: MessagingNames.GradingQueue,
    autoAck: false,
    consumer: consumer,
    cancellationToken: cts.Token);

Console.WriteLine($"Grading.Worker listening on '{MessagingNames.GradingQueue}' (host: {hostName}). Press Ctrl+C to exit.");

try
{
    await Task.Delay(Timeout.Infinite, cts.Token);
}
catch (OperationCanceledException) when (cts.IsCancellationRequested)
{
    // Graceful shutdown on Ctrl+C
}
