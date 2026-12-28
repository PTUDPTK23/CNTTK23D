using System.Globalization;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var host = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost";
var factory = new ConnectionFactory { HostName = host, ClientProvidedName = $"Grading.Worker-{StudentInfo.Mssv}" };
IConnection? connection = null;
var retryDelays = new[] { 1, 2, 4, 8 };
for (var attempt = 0; connection is null; attempt++)
{
    try
    {
        connection = await factory.CreateConnectionAsync();
    }
    catch (Exception ex) when (attempt < retryDelays.Length)
    {
        var jitterMs = Random.Shared.Next(0, 251);
        var delay = TimeSpan.FromSeconds(retryDelays[attempt]) + TimeSpan.FromMilliseconds(jitterMs);
        Console.WriteLine($"{StudentInfo.Tag} RabbitMQ chua san sang ({ex.GetType().Name}); thu lai sau {delay.TotalMilliseconds:0} ms ({attempt + 1}/{retryDelays.Length}).");
        await Task.Delay(delay);
    }
}
await using var ownedConnection = connection;
await using var channel = await ownedConnection.CreateChannelAsync();
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false, autoDelete: false, arguments: null);
await channel.ExchangeDeclareAsync(
    exchange: MessagingNames.SubmissionEventsExchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, args) =>
{
    var json = Encoding.UTF8.GetString(args.Body.Span);
    var job = JsonSerializer.Deserialize<GradingJobMessage>(json);
    if (job is null) { await channel.BasicNackAsync(args.DeliveryTag, multiple: false, requeue: false); return; }
    var score = Grade(job.AnswerText);
    await Task.Delay(TimeSpan.FromSeconds(2));

    var gradedEvent = new SubmissionGradedEvent(
        job.SubmissionId,
        job.AssignmentId,
        job.StudentId,
        score,
        "Graded",
        DateTimeOffset.UtcNow);

    await PublishGradedEventAsync(channel, gradedEvent);
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da cham submission {job.SubmissionId}: score={score}. Da phat event submission.graded.");
    await channel.BasicAckAsync(args.DeliveryTag, multiple: false);
};
await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer);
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
        mandatory: false,
        basicProperties: properties,
        body: body);
}

static int Grade(string text) => text.Trim().Length switch { >= 80 => 10, >= 40 => 8, >= 12 => 6, _ => 3 };
