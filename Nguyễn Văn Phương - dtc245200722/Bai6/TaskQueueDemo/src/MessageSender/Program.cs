using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

// Cach dung:
//   dotnet run --project src/MessageSender -- 5                 gui 5 viec "Cham bai"
//   dotnet run --project src/MessageSender -- 1 tam-thoi        viec bi loi tam lan dau (worker nack requeue)
//   dotnet run --project src/MessageSender -- 3 gap 3           3 viec, uu tien 3
//   dotnet run --project src/MessageSender -- hong              gui mot thong diep khong phai JSON
var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";   // 6.7

// 6.1: connection = mot duong TCP, channel = mot cuoc hoi thoai tren duong do
var factory = new ConnectionFactory { HostName = hostName };
await using var connection = await factory.CreateConnectionAsync("MessageSender");
await using var channel = await connection.CreateChannelAsync();

// 6.2: khai bao hang doi (idempotent), cung tham so voi ben nhan
await channel.QueueDeclareAsync(
    queue: QueueNames.TaskQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

if (args.Length > 0 && args[0] == "hong")
{
    // Thong diep hong: worker phai tu choi (nack, requeue=false)
    var bad = Encoding.UTF8.GetBytes("{ day-khong-phai-json");
    await channel.BasicPublishAsync(string.Empty, QueueNames.TaskQueue, mandatory: false,
        basicProperties: new BasicProperties { ContentType = "application/json", Persistent = true }, body: bad);
    Console.WriteLine($"Da gui 1 thong diep hong ({bad.Length} byte) vao '{QueueNames.TaskQueue}'.");
    return;
}

var count = args.Length > 0 && int.TryParse(args[0], out var n) ? n : 5;
var taskName = args.Length > 1 ? args[1] : "Cham bai";
var priority = args.Length > 2 && int.TryParse(args[2], out var p) ? p : 1;   // luyen tap PI 6.2

for (var i = 1; i <= count; i++)
{
    var message = new TaskMessage(
        TaskId: $"TASK-{i:0000}",
        TaskName: $"{taskName} {i}",
        Priority: priority,
        CreatedAt: DateTimeOffset.UtcNow);

    // 6.4: doi tuong -> JSON -> byte, kem thuoc tinh
    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
    var properties = new BasicProperties
    {
        ContentType = "application/json",
        MessageId = message.TaskId,
        Persistent = true
    };

    // exchange "" (mac dinh): routingKey = ten hang doi
    await channel.BasicPublishAsync(exchange: string.Empty,
        routingKey: QueueNames.TaskQueue, mandatory: false,
        basicProperties: properties, body: body);

    Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Da gui {message.TaskId}: {message.TaskName} (uu tien {priority}, {body.Length} byte)");
}

Console.WriteLine($"Xong. Da dua {count} cong viec vao '{QueueNames.TaskQueue}' tai {hostName}. Khong cho ai xu ly!");
