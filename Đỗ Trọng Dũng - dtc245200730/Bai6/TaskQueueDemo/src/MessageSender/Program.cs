using System.Globalization;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

// Dia chi broker: bien moi truong RabbitMQ__HostName, mac dinh localhost (khong ma cung)
var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";

// Connection = mot duong day TCP toi broker (dat, mo mot lan); channel = cuoc hoi thoai tren duong day do (re)
var factory = new ConnectionFactory
{
    HostName = hostName,
    VirtualHost = Environment.GetEnvironmentVariable("RabbitMQ__VirtualHost") ?? "/"
};
await using var connection = await factory.CreateConnectionAsync("MessageSender");
await using var channel = await connection.CreateChannelAsync(
    new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true));

// Khai bao hang doi: idempotent, ai chay truoc cung duoc, hai ben phai CUNG tham so
await channel.QueueDeclareAsync(
    queue: QueueNames.TaskQueue,
    durable: true,       // hang doi con sau khi broker khoi dong lai
    exclusive: false,
    autoDelete: false,
    arguments: null);

if (args is ["hong"])
{
    await channel.BasicPublishAsync(exchange: string.Empty, routingKey: QueueNames.TaskQueue,
        mandatory: true, basicProperties: new BasicProperties { ContentType = "application/json" },
        body: "{ day-khong-phai-json"u8.ToArray());
    Console.WriteLine("Da gui 1 thong diep hong de thu nhanh nack.");
    return;
}

// Doi so: <so viec> [ten viec] [uu tien]
var count = args.Length > 0 && int.TryParse(args[0], out var n) ? n : 5;
var taskName = args.Length > 1 ? args[1] : "Cham bai";
var priority = 1;
if (args.Length > 2 && (!int.TryParse(args[2], CultureInfo.InvariantCulture, out priority) || priority is < 1 or > 3))
{
    Console.Error.WriteLine("Uu tien chi nhan 1, 2 hoac 3.");
    Environment.ExitCode = 1;
    return;
}

for (var i = 1; i <= count; i++)
{
    var message = new TaskMessage(
        TaskId: $"TASK-{i:0000}",
        TaskName: $"{taskName} {i}",
        Priority: priority,
        CreatedAt: DateTimeOffset.UtcNow);

    // Doi tuong C# -> JSON -> byte UTF-8
    var body = JsonSerializer.SerializeToUtf8Bytes(message);
    var properties = new BasicProperties
    {
        ContentType = "application/json",   // bao ben nhan cach giai ma
        MessageId = message.TaskId,         // dinh danh de truy vet
        Persistent = true                   // ghi xuong dia
    };

    // Default exchange "": routingKey = ten hang doi -> gui thang vao MOT hang doi
    await channel.BasicPublishAsync(exchange: string.Empty, routingKey: QueueNames.TaskQueue,
        mandatory: true, basicProperties: properties, body: body);

    Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Da gui {message.TaskId}: {message.TaskName} ({body.Length} byte)");
}

// Gui xong la thoat: ben gui khong cho ai xu ly ("put khong chan")
Console.WriteLine($"Xong. Da dua {count} cong viec vao '{QueueNames.TaskQueue}' tai {hostName}. Khong cho ai xu ly!");
