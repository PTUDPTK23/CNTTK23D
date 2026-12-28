using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

// Doi so: [so viec=5] [ten viec="Cham bai"] [uu tien 1-3]   hoac   hong  (gui mot thong diep khong phai JSON)
var broken = args.Length > 0 && args[0] == "hong";
var count = !broken && args.Length > 0 ? int.Parse(args[0]) : 5;
var taskName = args.Length > 1 ? args[1] : "Cham bai";
var priority = args.Length > 2 ? Math.Clamp(int.Parse(args[2]), 1, 3) : 1;   // PI 6.2 cau 1

// Ma nguon 6.1 + 6.7: dia chi broker doc tu bien moi truong, khong ma cung.
var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
var factory = new ConnectionFactory { HostName = hostName };
await using var connection = await factory.CreateConnectionAsync("MessageSender");
await using var channel = await connection.CreateChannelAsync();

// Ma nguon 6.2: khai bao idempotent, cung tham so voi ben nhan.
await channel.QueueDeclareAsync(
    queue: QueueNames.TaskQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

if (broken)
{
    var bad = Encoding.UTF8.GetBytes("{ day-khong-phai-json");
    await channel.BasicPublishAsync(exchange: string.Empty, routingKey: QueueNames.TaskQueue,
        mandatory: false, basicProperties: new BasicProperties { Persistent = true }, body: bad);
    Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Da gui thong diep hong ({bad.Length} byte)");
    return;
}

// Ma nguon 6.4: doi tuong -> JSON -> byte, gui kem thuoc tinh.
for (var i = 1; i <= count; i++)
{
    var message = new TaskMessage(
        TaskId: $"TASK-{i:0000}",
        TaskName: $"{taskName} {i}",
        Priority: priority,
        CreatedAt: DateTimeOffset.UtcNow);

    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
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

    Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Da gui {message.TaskId}: {message.TaskName} ({body.Length} byte)");
}

Console.WriteLine($"Xong. Da dua {count} cong viec vao '{QueueNames.TaskQueue}' tai {hostName}. Khong cho ai xu ly!");
