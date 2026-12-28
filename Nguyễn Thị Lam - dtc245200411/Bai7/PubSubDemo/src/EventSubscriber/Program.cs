
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var factory = new ConnectionFactory
{
    HostName = "localhost",
    UserName = "guest",
    Password = "guest"
};

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

// Khai báo Topic Exchange
await channel.ExchangeDeclareAsync(
    exchange: EventNames.Exchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false,
    arguments: null);

// Chọn mẫu Routing Key
var bindingPattern = args.Length > 0 ? args[0] : "order.*";

// Tạo tên Queue riêng
var queueName = $"demo.subscriber.{bindingPattern
    .Replace("*", "star").Replace("#", "hash")}";

// Tạo Queue riêng cho Subscriber
await channel.QueueDeclareAsync(
    queue: queueName,
    durable: false,
    exclusive: true,
    autoDelete: true,
    arguments: null);

// Gắn Queue với Exchange bằng Routing Key
await channel.QueueBindAsync(
    queue: queueName,
    exchange: EventNames.Exchange,
    routingKey: bindingPattern,
    arguments: null);

Console.WriteLine(
    $"{StudentInfo.Tag} Subscriber đang lắng nghe: {bindingPattern}");

// Ghi nhớ EventId đã xử lý
var processedIds = new ConcurrentDictionary<string, byte>();

// Tạo Consumer
var consumer = new AsyncEventingBasicConsumer(channel);

consumer.ReceivedAsync += async (sender, eventArgs) =>
{
    var body = eventArgs.Body.ToArray();
    var message = Encoding.UTF8.GetString(body);

    using var document = JsonDocument.Parse(message);
    var evt = document.RootElement;

    var eventId = evt.GetProperty("EventId").GetString()!;

    // Nếu EventId đã tồn tại thì bỏ qua
    if (!processedIds.TryAdd(eventId, 0))
    {
        Console.WriteLine($"Bo qua trung lap: {eventId}");

        await channel.BasicAckAsync(
            deliveryTag: eventArgs.DeliveryTag,
            multiple: false);

        return;
    }

    // Xử lý sự kiện lần đầu
    Console.WriteLine("\nĐã nhận sự kiện:");
    Console.WriteLine(message);

    await channel.BasicAckAsync(
        deliveryTag: eventArgs.DeliveryTag,
        multiple: false);
};

// Bắt đầu nhận sự kiện
await channel.BasicConsumeAsync(
    queue: queueName,
    autoAck: false,
    consumer: consumer);

Console.WriteLine("Nhấn Ctrl + C để dừng Subscriber.");

// Giữ chương trình chạy
await Task.Delay(Timeout.Infinite);
