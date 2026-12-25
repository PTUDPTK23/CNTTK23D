// Bước 5: tạo hàng đợi riêng và bind theo mẫu (chưa nhận tin).
using EventContracts;
using RabbitMQ.Client;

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
Console.WriteLine($"{StudentInfo.Tag} (Buoc 5: chua nhan tin) Nhan Enter de thoat...");
Console.ReadLine();
