using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";

// Hỗ trợ truyền tham số dòng lệnh để test các trường hợp:
// 1. dotnet run --project src/MessageSender 5          -> gửi 5 việc bình thường
// 2. dotnet run --project src/MessageSender 1 tam-thoi -> gửi 1 việc giả lập lỗi tạm thời
// 3. dotnet run --project src/MessageSender hong       -> gửi 1 JSON hỏng để test requeue: false
var count = 5;
var taskName = "Cham bai";
var sendInvalidJson = false;

if (args.Length > 0)
{
    if (args[0].Equals("hong", StringComparison.OrdinalIgnoreCase))
    {
        sendInvalidJson = true;
        count = 1;
    }
    else if (int.TryParse(args[0], out var parsedCount))
    {
        count = parsedCount;
        if (args.Length > 1)
        {
            taskName = args[1];
        }
    }
}

var factory = new ConnectionFactory { HostName = hostName };
await using var connection = await factory.CreateConnectionAsync("MessageSender");
await using var channel = await connection.CreateChannelAsync();

await channel.QueueDeclareAsync(
    queue: QueueNames.TaskQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

if (sendInvalidJson)
{
    var badBody = Encoding.UTF8.GetBytes("{ day-khong-phai-json");
    var badProps = new BasicProperties
    {
        ContentType = "application/json",
        MessageId = "BAD-0001",
        Persistent = true
    };

    await channel.BasicPublishAsync(
        exchange: string.Empty,
        routingKey: QueueNames.TaskQueue,
        mandatory: false,
        basicProperties: badProps,
        body: badBody);

    Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Da gui thong diep JSON hong.");
    return;
}

for (var i = 1; i <= count; i++)
{
    var message = new TaskMessage(
        TaskId: $"TASK-{i:0000}",
        TaskName: $"{taskName} {i}",
        Priority: 1,
        CreatedAt: DateTimeOffset.UtcNow);

    var json = JsonSerializer.Serialize(message);
    var body = Encoding.UTF8.GetBytes(json);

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