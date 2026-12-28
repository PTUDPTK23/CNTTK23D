using System.Globalization;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var hostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost";
var factory = new ConnectionFactory
{
    HostName = hostName,
    ClientProvidedName = $"Grading.Worker-{StudentInfo.Mssv}"
};
await using var connection = await ConnectWithRetryAsync(factory, hostName);
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(
    queue: MessagingNames.GradingQueue, durable: true, exclusive: false,
    autoDelete: false, arguments: null);
await channel.ExchangeDeclareAsync(
    exchange: MessagingNames.SubmissionEventsExchange, type: ExchangeType.Topic,
    durable: true, autoDelete: false);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, eventArgs) =>
{
    var json = Encoding.UTF8.GetString(eventArgs.Body.Span);
    var job = JsonSerializer.Deserialize<GradingJobMessage>(json);
    if (job is null)
    {
        await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: false);
        return;
    }

    var score = Grade(job.AnswerText);
    await Task.Delay(TimeSpan.FromSeconds(2));
    var gradedEvent = new SubmissionGradedEvent(
        job.SubmissionId, job.AssignmentId, job.StudentId, score, "Graded", DateTimeOffset.UtcNow);
    // Phát sự kiện trước khi ACK để job có thể được giao lại nếu worker dừng giữa chừng.
    await PublishGradedEventAsync(channel, gradedEvent);
    Console.WriteLine(
        $"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da cham submission {job.SubmissionId}: score={score}. Da phat event submission.graded.");
    await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
};
await channel.BasicConsumeAsync(queue: MessagingNames.GradingQueue, autoAck: false, consumer: consumer);
Console.WriteLine($"{StudentInfo.Tag} Grading.Worker dang nghe job va se phat event submission.graded.");
Console.WriteLine($"{StudentInfo.Tag} Nhan Ctrl+C de dung worker.");
await Task.Delay(Timeout.InfiniteTimeSpan);

static async Task PublishGradedEventAsync(IChannel channel, SubmissionGradedEvent gradedEvent)
{
    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(gradedEvent));
    var properties = new BasicProperties
    {
        ContentType = "application/json",
        MessageId = gradedEvent.SubmissionId.ToString(CultureInfo.InvariantCulture),
        Type = nameof(SubmissionGradedEvent),
        Persistent = true
    };
    await channel.BasicPublishAsync(
        exchange: MessagingNames.SubmissionEventsExchange,
        routingKey: MessagingNames.SubmissionGradedRoutingKey,
        mandatory: false, basicProperties: properties, body: body);
}

static async Task<IConnection> ConnectWithRetryAsync(ConnectionFactory factory, string hostName)
{
    var retryDelaySeconds = 1;
    var random = Random.Shared;
    while (true)
    {
        try
        {
            return await factory.CreateConnectionAsync();
        }
        catch (Exception exception)
        {
            var jitterMs = random.Next(0, Math.Max(1, retryDelaySeconds * 250));
            var delay = TimeSpan.FromSeconds(retryDelaySeconds) + TimeSpan.FromMilliseconds(jitterMs);
            Console.WriteLine(
                $"{StudentInfo.Tag} Khong ket noi duoc RabbitMQ ({hostName}): {exception.Message}. Thu lai sau {delay.TotalSeconds:F1} giay.");
            await Task.Delay(delay);
            retryDelaySeconds = Math.Min(retryDelaySeconds * 2, 8);
        }
    }
}

static int Grade(string answerText) => answerText.Trim().Length switch
{
    >= 80 => 10,
    >= 40 => 8,
    >= 12 => 6,
    _ => 3
};
