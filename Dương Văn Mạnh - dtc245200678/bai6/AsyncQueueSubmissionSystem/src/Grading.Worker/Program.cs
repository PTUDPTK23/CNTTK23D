using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var workerName = args.Length > 0
    ? args[0]
    : (Environment.GetEnvironmentVariable("Worker__Name") ?? "W1");

var rabbitMqHostName = Environment.GetEnvironmentVariable("RabbitMq__HostName")
    ?? Environment.GetEnvironmentVariable("RabbitMQ__HostName")
    ?? "localhost";

var factory = new ConnectionFactory { HostName = rabbitMqHostName };
await using var connection = await factory.CreateConnectionAsync($"Grading.Worker-{workerName}");
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true,
    exclusive: false, autoDelete: false, arguments: null);

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

Console.WriteLine($"[{workerName}] Dang cho bai nop tu '{MessagingNames.GradingQueue}' tai {rabbitMqHostName}...");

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
        Console.WriteLine($"[Grading.Worker] Thong diep JSON hong (tag={ea.DeliveryTag}) -> nack, requeue=false");
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
        return;
    }

    if (job is null)
    {
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
        return;
    }

    var score = Grade(job.AnswerText);
    var redeliveredNote = ea.Redelivered ? " (GIAO LAI)" : "";
    Console.WriteLine($"[{workerName}] Nhan submission {job.SubmissionId} (priority={job.Priority}){redeliveredNote} -> dang cham 2s...");
    await Task.Delay(TimeSpan.FromSeconds(2)); // gia lap cham
    Console.WriteLine($"[{workerName}] Da cham submission {job.SubmissionId}: score={score}, priority={job.Priority}, student={job.StudentId}, assignment={job.AssignmentId}");
    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
};

await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer: consumer);

try
{
    await Task.Delay(Timeout.InfiniteTimeSpan, cts.Token);
}
catch (OperationCanceledException)
{
    Console.WriteLine("[Grading.Worker] Dang dung...");
}

static int Grade(string? answerText)
{
    var length = answerText?.Trim().Length ?? 0;
    return length switch
    {
        >= 80 => 10,
        >= 40 => 8,
        >= 12 => 6,
        _ => 3
    };
}
