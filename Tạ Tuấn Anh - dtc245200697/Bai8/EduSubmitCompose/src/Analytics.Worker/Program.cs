// BT1 - Analytics.Worker: subscriber thứ ba, đếm số bài đã nhận và số bài đã chấm.
// Thêm dịch vụ này không phải sửa Grading.Worker hay Notification.Api.
using System.Text;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var rabbitMqHostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost";

var factory = new ConnectionFactory
{
    HostName = rabbitMqHostName,
    ClientProvidedName = $"Analytics.Worker-{StudentInfo.Mssv}"
};

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.ExchangeDeclareAsync(
    exchange: MessagingNames.SubmissionEventsExchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false);

// Hàng đợi bền riêng, bind hai routing key.
await channel.QueueDeclareAsync(
    queue: MessagingNames.AnalyticsQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

string[] routingKeys = [MessagingNames.SubmissionReceivedRoutingKey, MessagingNames.SubmissionGradedRoutingKey];
foreach (var routingKey in routingKeys)
{
    await channel.QueueBindAsync(
        queue: MessagingNames.AnalyticsQueue,
        exchange: MessagingNames.SubmissionEventsExchange,
        routingKey: routingKey);
}

// Mặc định mỗi channel xử lý tuần tự từng tin nên hai biến đếm không bị tranh chấp.
var receivedCount = 0;
var gradedCount = 0;

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, eventArgs) =>
{
    if (eventArgs.RoutingKey == MessagingNames.SubmissionReceivedRoutingKey) receivedCount++;
    else if (eventArgs.RoutingKey == MessagingNames.SubmissionGradedRoutingKey) gradedCount++;

    var json = Encoding.UTF8.GetString(eventArgs.Body.Span);
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] {eventArgs.RoutingKey} {json}");
    Console.WriteLine($"{StudentInfo.Tag}   Thong ke: da nhan {receivedCount} bai, da cham {gradedCount} bai");

    await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
};

await channel.BasicConsumeAsync(
    queue: MessagingNames.AnalyticsQueue,
    autoAck: false,
    consumer: consumer);

Console.WriteLine($"{StudentInfo.Tag} Analytics.Worker dang nghe {string.Join(" + ", routingKeys)}");
Console.WriteLine($"{StudentInfo.Tag} Nhan Ctrl+C de dung.");
await Task.Delay(Timeout.InfiniteTimeSpan);
