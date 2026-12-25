using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost",
    ClientProvidedName = $"Grading.Worker-{StudentInfo.Mssv}"
};

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.QueueDeclareAsync(
    MessagingNames.GradingQueue,
    durable: true,
    exclusive: false,
    autoDelete: false);

await channel.ExchangeDeclareAsync(
    MessagingNames.SubmissionEventsExchange,
    ExchangeType.Topic,
    durable: true,
    autoDelete: false);

var consumer = new AsyncEventingBasicConsumer(channel);

consumer.ReceivedAsync += async (_, ea) =>
{
    var job = JsonSerializer.Deserialize<GradingJobMessage>(
        Encoding.UTF8.GetString(ea.Body.Span));

    if (job is null)
    {
        await channel.BasicNackAsync(
            ea.DeliveryTag,
            multiple: false,
            requeue: false);
        return;
    }

    await Task.Delay(TimeSpan.FromSeconds(2));

    var score = job.AnswerText.Trim().Length switch
    {
        >= 80 => 10,
        >= 40 => 8,
        >= 12 => 6,
        _ => 3
    };

    var graded = new SubmissionGradedEvent(
        job.SubmissionId,
        job.AssignmentId,
        job.StudentId,
        score,
        "Graded",
        DateTimeOffset.UtcNow);

    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(graded));

    var properties = new BasicProperties
    {
        ContentType = "application/json",
        MessageId = job.SubmissionId.ToString(),
        Type = nameof(SubmissionGradedEvent),
        Persistent = true
    };

    await channel.BasicPublishAsync(
        MessagingNames.SubmissionEventsExchange,
        MessagingNames.SubmissionGradedRoutingKey,
        mandatory: false,
        basicProperties: properties,
        body: body);

    Console.WriteLine(
        $"{StudentInfo.Tag} Da cham submission {job.SubmissionId}: score={score}. " +
        "Da phat event submission.graded.");

    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
};

await channel.BasicConsumeAsync(
    MessagingNames.GradingQueue,
    autoAck: false,
    consumer);

Console.WriteLine(
    $"{StudentInfo.Tag} Grading.Worker dang nghe job va se phat event submission.graded.");

await Task.Delay(Timeout.InfiniteTimeSpan);
