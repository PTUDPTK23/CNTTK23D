using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost",
    ClientProvidedName = $"Analytics.Worker-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic,
    durable: true, autoDelete: false);
await channel.QueueDeclareAsync(MessagingNames.AnalyticsQueue, durable: true, exclusive: false,
    autoDelete: false, arguments: null);
foreach (var key in new[] { MessagingNames.SubmissionReceivedRoutingKey, MessagingNames.SubmissionGradedRoutingKey })
    await channel.QueueBindAsync(MessagingNames.AnalyticsQueue, MessagingNames.SubmissionEventsExchange, key);

var receivedIds = new HashSet<int>();
var gradedIds = new HashSet<int>();
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, e) =>
{
    var json = Encoding.UTF8.GetString(e.Body.Span);
    try
    {
        if (e.RoutingKey == MessagingNames.SubmissionReceivedRoutingKey)
        {
            var evt = JsonSerializer.Deserialize<SubmissionReceivedEvent>(json) ?? throw new JsonException();
            receivedIds.Add(evt.SubmissionId);
        }
        else if (e.RoutingKey == MessagingNames.SubmissionGradedRoutingKey)
        {
            var evt = JsonSerializer.Deserialize<SubmissionGradedEvent>(json) ?? throw new JsonException();
            gradedIds.Add(evt.SubmissionId);
        }
        Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] {e.RoutingKey} {json}");
        Console.WriteLine($"{StudentInfo.Tag} Thong ke: da nhan {receivedIds.Count} bai, da cham {gradedIds.Count} bai");
        await channel.BasicAckAsync(e.DeliveryTag, multiple: false);
    }
    catch (JsonException)
    {
        await channel.BasicNackAsync(e.DeliveryTag, multiple: false, requeue: false);
    }
};
await channel.BasicConsumeAsync(MessagingNames.AnalyticsQueue, autoAck: false, consumer: consumer);
Console.WriteLine($"{StudentInfo.Tag} Analytics.Worker dang nghe submission.received + submission.graded");
await Task.Delay(Timeout.InfiniteTimeSpan);
