using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

// 1. Kết nối RabbitMQ
var hostName =
    Environment.GetEnvironmentVariable("RabbitMQ__HostName")
    ?? "localhost";

var factory = new ConnectionFactory
{
    HostName = hostName
};

await using var connection =
    await factory.CreateConnectionAsync("MessageSender");

await using var channel =
    await connection.CreateChannelAsync();

// 2. Khai báo Queue
await channel.QueueDeclareAsync(
    queue: QueueNames.TaskQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

// 3. Gửi thông điệp hỏng để thử NACK
if (args.Length > 0 &&
    args[0].Equals("hong", StringComparison.OrdinalIgnoreCase))
{
    var body = Encoding.UTF8.GetBytes("{ day-khong-phai-json");

    var properties = new BasicProperties
    {
        ContentType = "application/json",
        MessageId = "BAD-MESSAGE",
        Persistent = true
    };

    await channel.BasicPublishAsync(
        exchange: string.Empty,
        routingKey: QueueNames.TaskQueue,
        mandatory: false,
        basicProperties: properties,
        body: body);

    Console.WriteLine("Da gui thong diep hong!");
    return;
}

// 4. Đọc số lượng công việc
var count = 5;

if (args.Length > 0 &&
    (!int.TryParse(args[0], out count) || count <= 0))
{
    Console.Error.WriteLine(
        "So luong cong viec phai la so nguyen duong.");
    return;
}

var taskName = args.Length >= 2
    ? args[1]
    : "Cham bai";

Console.WriteLine($"Dang ket noi RabbitMQ tai {hostName}...");
Console.WriteLine($"Queue: {QueueNames.TaskQueue}");
Console.WriteLine($"Bat dau gui {count} cong viec...");

// 5. Tạo và gửi thông điệp
for (var i = 1; i <= count; i++)
{
    var message = new TaskMessage(
        TaskId: $"TASK-{i:0000}",
        TaskName: $"{taskName} {i}",
        Priority: 1,
        CreatedAt: DateTimeOffset.UtcNow);

    var body = Encoding.UTF8.GetBytes(
        JsonSerializer.Serialize(message));

    var properties = new BasicProperties
    {
        ContentType = "application/json",
        MessageId = message.TaskId,
        Persistent = true
    };

    await channel.BasicPublishAsync(
        exchange: string.Empty,
        routingKey: QueueNames.TaskQueue,
        mandatory: false,
        basicProperties: properties,
        body: body);

    Console.WriteLine(
        $"Da gui {message.TaskId}: {message.TaskName}");
}

Console.WriteLine(
    $"Xong. Da dua {count} cong viec vao '{QueueNames.TaskQueue}'.");