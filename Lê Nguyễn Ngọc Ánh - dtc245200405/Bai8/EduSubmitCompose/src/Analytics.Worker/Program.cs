using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text.Json;

var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"Analytics.Worker-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic, durable: true, autoDelete: false);
await channel.QueueDeclareAsync(MessagingNames.AnalyticsQueue, durable: true, exclusive: false, autoDelete: false);
foreach (var key in new[] { MessagingNames.SubmissionReceivedRoutingKey, MessagingNames.SubmissionGradedRoutingKey })
    await channel.QueueBindAsync(MessagingNames.AnalyticsQueue, MessagingNames.SubmissionEventsExchange, key);

var received = new HashSet<int>();
var graded = new HashSet<int>();
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    using var json = JsonDocument.Parse(delivery.Body);
    var id = json.RootElement.GetProperty("SubmissionId").GetInt32();
    var ids = delivery.RoutingKey == MessagingNames.SubmissionReceivedRoutingKey ? received : graded;
    if (ids.Add(id))
    {
        Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] {delivery.RoutingKey} #{id}");
        Console.WriteLine($"{StudentInfo.Tag} Thong ke: da nhan {received.Count} bai, da cham {graded.Count} bai");
    }
    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
};
await channel.BasicConsumeAsync(MessagingNames.AnalyticsQueue, autoAck: false, consumer: consumer);
Console.WriteLine($"{StudentInfo.Tag} Analytics.Worker dang nghe submission.received + submission.graded");
await Task.Delay(Timeout.Infinite);
