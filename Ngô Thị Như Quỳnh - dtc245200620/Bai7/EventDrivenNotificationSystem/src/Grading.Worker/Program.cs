using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var key = args.FirstOrDefault() ?? MessagingNames.GradedKey;
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "127.0.0.1",
    ClientProvidedName = $"Grading.Worker-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true, true));
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, true, false, false);
await channel.ExchangeDeclareAsync(MessagingNames.Exchange, ExchangeType.Topic, durable: true);
await channel.BasicQosAsync(0, 1, false);
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    GradingJob? job;
    try { job = JsonSerializer.Deserialize<GradingJob>(delivery.Body.Span); }
    catch (JsonException) { job = null; }
    if (job is null || string.IsNullOrWhiteSpace(job.AnswerText))
    {
        await channel.BasicNackAsync(delivery.DeliveryTag, false, false);
        return;
    }

    var score = job.AnswerText.Trim().Length switch
    {
        >= 80 => 10,
        >= 40 => 8,
        >= 12 => 6,
        _ => 3
    };
    await Task.Delay(TimeSpan.FromSeconds(2));
    var graded = new SubmissionGraded(job.SubmissionId, job.AssignmentId, job.StudentId,
        score, "Graded", DateTimeOffset.UtcNow);
    try
    {
        await channel.BasicPublishAsync(MessagingNames.Exchange, key, false,
            new BasicProperties { Persistent = true, MessageId = job.SubmissionId.ToString() },
            JsonSerializer.SerializeToUtf8Bytes(graded));
        Console.WriteLine($"{StudentInfo.Tag} Da cham {job.SubmissionId}, score={score}. Da phat {key}.");
        await channel.BasicAckAsync(delivery.DeliveryTag, false);
    }
    catch (Exception error)
    {
        Console.Error.WriteLine($"{StudentInfo.Tag} Loi xu ly {job.SubmissionId}: {error.Message}");
        await channel.BasicNackAsync(delivery.DeliveryTag, false, true);
    }
};

await channel.BasicConsumeAsync(MessagingNames.GradingQueue, false, consumer);
Console.WriteLine($"{StudentInfo.Tag} Grading.Worker dang nghe | routing key: {key}");
await Task.Delay(Timeout.InfiniteTimeSpan);
