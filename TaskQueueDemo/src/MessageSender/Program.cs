using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

var count = args.Length > 0 && int.TryParse(args[0], out var parsedCount) ? parsedCount : 5;
var taskName = args.Length > 1 ? args[1] : (args.Length == 1 && !int.TryParse(args[0], out _) ? args[0] : "Cham bai");

var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
var factory = new ConnectionFactory { HostName = hostName };
await using var connection = await factory.CreateConnectionAsync("MessageSender");
await using var channel = await connection.CreateChannelAsync();

await channel.QueueDeclareAsync(
    queue: QueueNames.TaskQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

if (taskName == "hong")
{
    var badBody = Encoding.UTF8.GetBytes("{ day-khong-phai-json");
    var props = new BasicProperties { ContentType = "application/json", Persistent = true };
    await channel.BasicPublishAsync(string.Empty, QueueNames.TaskQueue, false, props, badBody);
    Console.WriteLine("[x] Da gui thong diep hong JSON");
    return;
}

for (var i = 1; i <= count; i++)
{
    var message = new TaskMessage(
        TaskId: $"TASK-{i:0000}",
        TaskName: $"{taskName} {i}",
        Priority: 1,
        CreatedAt: DateTimeOffset.UtcNow);

    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
    var properties = new BasicProperties
    {
        ContentType = "application/json",
        MessageId = message.TaskId,
        Persistent = true
    };

    await channel.BasicPublishAsync(string.Empty, QueueNames.TaskQueue, false, properties, body);
    Console.WriteLine($"[x] Da gui {message.TaskId}: {message.TaskName}");
}
