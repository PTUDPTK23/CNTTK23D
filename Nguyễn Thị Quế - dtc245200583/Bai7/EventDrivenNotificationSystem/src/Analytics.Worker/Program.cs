// See https://aka.ms/new-console-template for more information
using System.Collections.Concurrent;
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
await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic, durable: true, autoDelete: false);
await channel.QueueDeclareAsync(MessagingNames.AnalyticsQueue, durable: true, exclusive: false, autoDelete: false);
await channel.QueueBindAsync(MessagingNames.AnalyticsQueue, MessagingNames.SubmissionEventsExchange, "submission.*");
var received = 0;
var graded = 0;
Console.WriteLine($"{StudentInfo.Tag} Analytics.Worker dang nghe submission.received + submission.graded");
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, e) =>
{
    var json = Encoding.UTF8.GetString(e.Body.Span);
    if (e.RoutingKey == MessagingNames.SubmissionReceivedRoutingKey) received++;
    if (e.RoutingKey == MessagingNames.SubmissionGradedRoutingKey) graded++;
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] {e.RoutingKey}  {json}");
    Console.WriteLine($"{StudentInfo.Tag}     Thong ke: da nhan {received} bai, da cham {graded} bai");
    await channel.BasicAckAsync(e.DeliveryTag, false);
};
await channel.BasicConsumeAsync(MessagingNames.AnalyticsQueue, autoAck: false, consumer);
await Task.Delay(Timeout.InfiniteTimeSpan);
