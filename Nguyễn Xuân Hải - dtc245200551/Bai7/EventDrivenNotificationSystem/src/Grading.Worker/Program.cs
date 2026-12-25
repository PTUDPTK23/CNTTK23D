using System.Globalization;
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
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false,
    autoDelete: false, arguments: null);
await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic,
    durable: true, autoDelete: false);
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, e) =>
{
    GradingJobMessage? job;
    try { job = JsonSerializer.Deserialize<GradingJobMessage>(e.Body.Span); }
    catch (JsonException) { job = null; }
    if (job is null)
    {
        await channel.BasicNackAsync(e.DeliveryTag, multiple: false, requeue: false);
        return;
    }
    var score = Grade(job.AnswerText);
    await Task.Delay(TimeSpan.FromSeconds(2));
    var evt = new SubmissionGradedEvent(job.SubmissionId, job.AssignmentId, job.StudentId,
        score, "Graded", DateTimeOffset.UtcNow);
    // Phát trước, ack job sau. Worker không gọi HTTP tới Notification.Api.
    await PublishGradedEventAsync(channel, evt);
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da cham submission {job.SubmissionId}: score={score}. Da phat event submission.graded.");
    await channel.BasicAckAsync(e.DeliveryTag, multiple: false);
};
await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer: consumer);
Console.WriteLine($"{StudentInfo.Tag} Grading.Worker dang nghe job; Ctrl+C de dung.");
await Task.Delay(Timeout.InfiniteTimeSpan);

static async Task PublishGradedEventAsync(IChannel channel, SubmissionGradedEvent evt)
{
    var properties = new BasicProperties
    {
        ContentType = "application/json", MessageId = evt.SubmissionId.ToString(CultureInfo.InvariantCulture),
        Type = nameof(SubmissionGradedEvent), Persistent = true
    };
    await channel.BasicPublishAsync(exchange: MessagingNames.SubmissionEventsExchange,
        routingKey: MessagingNames.SubmissionGradedRoutingKey, // PT3: tạm đổi thành "submission.grade"
        mandatory: false, basicProperties: properties, body: JsonSerializer.SerializeToUtf8Bytes(evt));
}
static int Grade(string text) => text.Trim().Length switch
{
    >= 80 => 10, >= 40 => 8, >= 12 => 6, _ => 3
};
