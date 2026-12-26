using System.Text.Json;
using System.Text;
using System.Globalization;
using EduSubmit.Contracts;
using RabbitMQ.Client;

var host = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost";
var factory = new ConnectionFactory { HostName = host, ClientProvidedName = $"Analytics.Worker-{StudentInfo.Mssv}" };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic, durable: true, autoDelete: false);
const string queue = "edusubmit.analytics.submission-events";
await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false);
await channel.QueueBindAsync(queue, MessagingNames.SubmissionEventsExchange, "submission.*");
var received = 0;
var graded = 0;
var consumer = new RabbitMQ.Client.Events.AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    var json = Encoding.UTF8.GetString(ea.Body.Span);
    if (ea.RoutingKey == "submission.received") received++;
    if (ea.RoutingKey == MessagingNames.SubmissionGradedRoutingKey) graded++;
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] {ea.RoutingKey} {json}");
    Console.WriteLine($"Thong ke: da nhan {received} bai, da cham {graded} bai");
    await channel.BasicAckAsync(ea.DeliveryTag, false);
};
await channel.BasicConsumeAsync(queue, autoAck: false, consumer);
Console.WriteLine($"{StudentInfo.Tag} Analytics.Worker dang nghe submission.received + submission.graded");
await Task.Delay(Timeout.InfiniteTimeSpan);
