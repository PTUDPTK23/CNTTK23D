// ===== Bài 7 – BT1: Analytics.Worker – dịch vụ thứ ba nghe sự kiện, đếm bài đã nhận / đã chấm =====
// Thêm dịch vụ này KHÔNG sửa dòng nào ở Grading.Worker và Notification.Api.
// Chạy: dotnet run --project src/Analytics.Worker
using System.Text;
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

await channel.ExchangeDeclareAsync(
    exchange: MessagingNames.SubmissionEventsExchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false);

// Hàng đợi BỀN riêng: nhận bản sao, không tranh sự kiện với Notification.Api
await channel.QueueDeclareAsync(
    queue: MessagingNames.AnalyticsQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

// Một hàng đợi, HAI binding
string[] routingKeys = [MessagingNames.SubmissionReceivedRoutingKey, MessagingNames.SubmissionGradedRoutingKey];
foreach (var routingKey in routingKeys)
{
    await channel.QueueBindAsync(
        queue: MessagingNames.AnalyticsQueue,
        exchange: MessagingNames.SubmissionEventsExchange,
        routingKey: routingKey);
}

// Xử lý lần lượt từng tin (mặc định của RabbitMQ.Client) nên biến đếm thường là đủ
var received = 0;
var graded = 0;

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, eventArgs) =>
{
    var json = Encoding.UTF8.GetString(eventArgs.Body.Span);

    if (eventArgs.RoutingKey == MessagingNames.SubmissionReceivedRoutingKey) received++;
    else if (eventArgs.RoutingKey == MessagingNames.SubmissionGradedRoutingKey) graded++;

    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] {eventArgs.RoutingKey,-20} {json}");
    Console.WriteLine($"{StudentInfo.Tag}     Thong ke: da nhan {received} bai, da cham {graded} bai");

    await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
};

await channel.BasicConsumeAsync(
    queue: MessagingNames.AnalyticsQueue,
    autoAck: false,
    consumer: consumer);

Console.WriteLine($"{StudentInfo.Tag} Analytics.Worker dang nghe {string.Join(" + ", routingKeys)}");
Console.WriteLine($"{StudentInfo.Tag} Nhan Ctrl+C de dung.");
await Task.Delay(Timeout.InfiniteTimeSpan);
