using System.Text;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using EduSubmit.Contracts;

var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost",
    ClientProvidedName = $"Analytics.Worker-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic, durable: true, autoDelete: false);
await channel.QueueDeclareAsync(MessagingNames.AnalyticsQueue, durable: true, exclusive: false, autoDelete: false);
await channel.QueueBindAsync(MessagingNames.AnalyticsQueue, MessagingNames.SubmissionEventsExchange, MessagingNames.SubmissionReceivedRoutingKey);
await channel.QueueBindAsync(MessagingNames.AnalyticsQueue, MessagingNames.SubmissionEventsExchange, MessagingNames.SubmissionGradedRoutingKey);

var received = 0;
var graded = 0;
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, e) =>
{
    var json = Encoding.UTF8.GetString(e.Body.Span);
    switch (e.RoutingKey)
    {
        case MessagingNames.SubmissionReceivedRoutingKey: received++; break;
        case MessagingNames.SubmissionGradedRoutingKey: graded++; break;
        default:
            await channel.BasicNackAsync(e.DeliveryTag, multiple: false, requeue: false);
            return;
    }
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] {e.RoutingKey} {json}");
    Console.WriteLine($"{StudentInfo.Tag} Thong ke: da nhan {received} bai, da cham {graded} bai");
    await channel.BasicAckAsync(e.DeliveryTag, multiple: false);
};
await channel.BasicConsumeAsync(MessagingNames.AnalyticsQueue, autoAck: false, consumer: consumer);
Console.WriteLine($"{StudentInfo.Tag} Analytics.Worker dang nghe submission.received + submission.graded");
await Task.Delay(Timeout.InfiniteTimeSpan);