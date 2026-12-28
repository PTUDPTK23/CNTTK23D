using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var factory = new ConnectionFactory { HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost",
    ClientProvidedName = $"Analytics.Worker-{StudentInfo.Mssv}", AutomaticRecoveryEnabled = true };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic, durable: true, autoDelete: false);
await channel.QueueDeclareAsync(MessagingNames.AnalyticsQueue, durable: true, exclusive: false, autoDelete: false);
await channel.QueueBindAsync(MessagingNames.AnalyticsQueue, MessagingNames.SubmissionEventsExchange, "submission.*");
await channel.BasicQosAsync(0, 1, false);
var seen = new HashSet<(string, int)>();
var received = 0;
var graded = 0;
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    try
    {
        var json = Encoding.UTF8.GetString(delivery.Body.Span);
        using var doc = JsonDocument.Parse(json);
        var id = doc.RootElement.GetProperty("SubmissionId").GetInt32();
        if (seen.Add((delivery.RoutingKey, id)))
        {
            if (delivery.RoutingKey == MessagingNames.SubmissionReceivedRoutingKey) received++;
            if (delivery.RoutingKey == MessagingNames.SubmissionGradedRoutingKey) graded++;
            Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] {delivery.RoutingKey} {json}");
            Console.WriteLine($"{StudentInfo.Tag} Thong ke: da nhan {received} bai, da cham {graded} bai");
        }
        await channel.BasicAckAsync(delivery.DeliveryTag, false);
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"{StudentInfo.Tag} Su kien hong: {ex.Message}");
        await channel.BasicNackAsync(delivery.DeliveryTag, false, false);
    }
};
await channel.BasicConsumeAsync(MessagingNames.AnalyticsQueue, false, consumer);
Console.WriteLine($"{StudentInfo.Tag} Analytics.Worker dang nghe submission.received + submission.graded");
await Task.Delay(Timeout.InfiniteTimeSpan);

