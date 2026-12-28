using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"Grading.Worker-{StudentInfo.Mssv}"
};
IConnection? connection = null;
for (int attempt = 0; connection is null; attempt++)
{
    try { connection = await factory.CreateConnectionAsync(); }
    catch (RabbitMQ.Client.Exceptions.BrokerUnreachableException) when (attempt < 4)
    {
        int delay = (1 << attempt) * 1000 + Random.Shared.Next(0, 200);
        Console.WriteLine($"{StudentInfo.Tag} RabbitMQ chua san sang, thu lai sau {delay} ms");
        await Task.Delay(delay);
    }
}
await using var connectionLifetime = connection;
await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true, true));
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false, autoDelete: false);
await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic, durable: true, autoDelete: false);
await channel.BasicQosAsync(0, 1, false);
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
    if (job is null || string.IsNullOrWhiteSpace(job.AnswerText))
    {
        await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
        return;
    }
    await Task.Delay(2000);
    var score = job.AnswerText.Length switch { >= 80 => 10, >= 40 => 8, >= 12 => 6, _ => 3 };
    var evt = new SubmissionGradedEvent(job.SubmissionId, job.AssignmentId, job.StudentId, score, "Graded", DateTimeOffset.UtcNow);
    var props = new BasicProperties { Persistent = true, MessageId = job.SubmissionId.ToString(), ContentType = "application/json" };
    await channel.BasicPublishAsync(exchange: MessagingNames.SubmissionEventsExchange,
        routingKey: MessagingNames.SubmissionGradedRoutingKey, mandatory: false,
        basicProperties: props, body: JsonSerializer.SerializeToUtf8Bytes(evt));
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da cham submission {job.SubmissionId}: score={score}. Da phat {MessagingNames.SubmissionGradedRoutingKey}");
    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
};
await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer: consumer);
Console.WriteLine($"{StudentInfo.Tag} Grading.Worker dang nghe job.");
await Task.Delay(Timeout.Infinite);
