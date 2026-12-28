using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName")
    ?? "localhost";

var factory = new ConnectionFactory { HostName = hostName };
await using var connection = await factory.CreateConnectionAsync("MessageSender");
await using var channel = await connection.CreateChannelAsync();

await channel.QueueDeclareAsync(
    queue: QueueNames.TaskQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

if (args.Length > 0 && string.Equals(args[0], "hong", StringComparison.OrdinalIgnoreCase))
{
    var brokenJson = "{ day-khong-phai-json";
    var brokenBody = Encoding.UTF8.GetBytes(brokenJson);
    var brokenProps = new BasicProperties
    {
        ContentType = "application/json",
        MessageId = "TASK-BROKEN",
        Persistent = true
    };
    await channel.BasicPublishAsync(
        exchange: string.Empty,
        routingKey: QueueNames.TaskQueue,
        mandatory: false,
        basicProperties: brokenProps,
        body: brokenBody);

    Console.WriteLine($"[{DateTimeOffset.Now:HH:mm:ss.fff}] Da gui thong diep hong ({brokenBody.Length} byte): {brokenJson}");
    return;
}

var count = args.Length > 0 && int.TryParse(args[0], out var parsedCount) && parsedCount > 0
    ? parsedCount
    : 5;
var taskName = args.Length > 1 ? args[1] : "Cham bai";
var priority = args.Length > 2 && int.TryParse(args[2], out var parsedPriority)
    ? parsedPriority
    : 1;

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

    Console.WriteLine($"[{DateTimeOffset.Now:HH:mm:ss.fff}] Da gui {message.TaskId}: {message.TaskName} ({body.Length} byte)");
}

Console.WriteLine($"Xong. Da dua {count} cong viec vao '{QueueNames.TaskQueue}' tai {hostName}. Khong cho ai xu ly!");
