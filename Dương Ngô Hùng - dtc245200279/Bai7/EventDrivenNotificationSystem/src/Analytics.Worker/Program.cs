// ===== Bài 7 – BT1: Analytics.Worker – đếm bài đã nhận và đã chấm, KHÔNG sửa Grading.Worker và Notification.Api =====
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

await channel.ExchangeDeclareAsync(
    exchange: MessagingNames.SubmissionEventsExchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false);

// Hàng đợi RIÊNG: nhận bản sao sự kiện, không giành của Notification.Api
await channel.QueueDeclareAsync(
    queue: MessagingNames.AnalyticsQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

foreach (var routingKey in new[] { MessagingNames.SubmissionReceivedRoutingKey, MessagingNames.SubmissionGradedRoutingKey })
{
    await channel.QueueBindAsync(
        queue: MessagingNames.AnalyticsQueue,
        exchange: MessagingNames.SubmissionEventsExchange,
        routingKey: routingKey);
}

// Nhớ mã bài thay vì cộng dồn: sự kiện bị giao lại không làm số đếm sai.
// shortcut: chỉ lưu trong bộ nhớ, tắt worker là đếm lại từ 0; cần số liệu lâu dài thì chuyển sang CSDL.
var receivedIds = new HashSet<int>();
var gradedIds = new HashSet<int>();

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, eventArgs) =>
{
    var json = Encoding.UTF8.GetString(eventArgs.Body.Span);

    switch (eventArgs.RoutingKey)
    {
        case MessagingNames.SubmissionReceivedRoutingKey:
            receivedIds.Add(JsonSerializer.Deserialize<SubmissionReceivedEvent>(json)!.SubmissionId);
            break;
        case MessagingNames.SubmissionGradedRoutingKey:
            gradedIds.Add(JsonSerializer.Deserialize<SubmissionGradedEvent>(json)!.SubmissionId);
            break;
    }

    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] {eventArgs.RoutingKey,-20} {json}");
    Console.WriteLine($"{StudentInfo.Tag}     Thong ke: da nhan {receivedIds.Count} bai, da cham {gradedIds.Count} bai");

    await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
};

await channel.BasicConsumeAsync(
    queue: MessagingNames.AnalyticsQueue,
    autoAck: false,
    consumer: consumer);

Console.WriteLine($"{StudentInfo.Tag} Analytics.Worker dang nghe submission.received + submission.graded");
Console.WriteLine($"{StudentInfo.Tag} Nhan Ctrl+C de dung.");
await Task.Delay(Timeout.InfiniteTimeSpan);
