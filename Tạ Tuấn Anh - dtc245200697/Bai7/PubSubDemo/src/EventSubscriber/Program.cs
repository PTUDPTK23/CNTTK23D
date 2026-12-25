// EventSubscriber = bên đăng ký. Mỗi subscriber có hàng đợi riêng nên nhận bản sao sự kiện,
// không tranh nhau như các worker chung hàng đợi ở Bài 6.
//   dotnet run --project src/EventSubscriber -- "order.*"
//   dotnet run --project src/EventSubscriber -- "user.*"
//   dotnet run --project src/EventSubscriber -- "#"
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
var bindingPattern = args.Length > 0 ? args[0] : "order.*";

var factory = new ConnectionFactory
{
    HostName = hostName,
    ClientProvidedName = $"EventSubscriber-{bindingPattern}-{StudentInfo.Mssv}"
};

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

// 1. Khai báo exchange giống hệt bên publisher: ai chạy trước cũng được.
await channel.ExchangeDeclareAsync(
    exchange: EventNames.Exchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false,
    arguments: null);

// 2. Hàng đợi riêng của subscriber này, tự xóa khi subscriber tắt.
var queueName = $"demo.subscriber.{bindingPattern.Replace("*", "star").Replace("#", "hash")}";
await channel.QueueDeclareAsync(
    queue: queueName,
    durable: false,
    exclusive: true,
    autoDelete: true,
    arguments: null);

// 3. Đăng ký hàng đợi với exchange theo mẫu.
await channel.QueueBindAsync(
    queue: queueName,
    exchange: EventNames.Exchange,
    routingKey: bindingPattern,
    arguments: null);

Console.WriteLine($"{StudentInfo.Tag} Subscriber dang lang nghe: exchange={EventNames.Exchange}, pattern={bindingPattern}");
Console.WriteLine($"{StudentInfo.Tag} Queue: {queueName}");

// EventId đã xử lý. Nằm trong RAM: tắt tiến trình là mất, hệ thống thật dùng CSDL/Redis.
var processedIds = new ConcurrentDictionary<string, byte>();

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, eventArgs) =>
{
    var json = Encoding.UTF8.GetString(eventArgs.Body.Span);
    var evt = JsonSerializer.Deserialize<DemoEvent>(json);   // trường lạ (Priority) bị bỏ qua

    if (evt is null)
    {
        await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: false);
        return;
    }

    // EventId đã gặp thì bỏ qua, nhưng vẫn ack để RabbitMQ xóa tin.
    if (!processedIds.TryAdd(evt.EventId, 0))
    {
        Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Bo qua trung lap: {evt.EventId}");
        await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
        return;
    }

    Console.WriteLine(
        $"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Nhan: {evt.EventId} [{eventArgs.RoutingKey}] v{evt.Version} - {evt.Message}");

    await Task.Delay(TimeSpan.FromMilliseconds(500));        // giả lập thời gian xử lý
    await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
};

await channel.BasicConsumeAsync(
    queue: queueName,
    autoAck: false,
    consumer: consumer);

Console.WriteLine($"{StudentInfo.Tag} Nhan Ctrl+C de dung.");
await Task.Delay(Timeout.InfiniteTimeSpan);
