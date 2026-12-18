using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

var sendInvalidJson = args is ["hong"];
var count = 5;
if (!sendInvalidJson && args.Length > 0 && (!int.TryParse(args[0], out count) || count < 1))
{
    Console.Error.WriteLine("Usage: MessageSender [count [task-name]] or MessageSender hong");
    return 1;
}

var taskName = args.Length > 1 ? string.Join(' ', args.Skip(1)) : "Cham bai";
var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
var factory = new ConnectionFactory { HostName = hostName };
await using var connection = await factory.CreateConnectionAsync("MessageSender");
await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(
    publisherConfirmationsEnabled: true,
    publisherConfirmationTrackingEnabled: true));

await channel.QueueDeclareAsync(
    queue: QueueNames.TaskQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

if (sendInvalidJson)
{
    await channel.BasicPublishAsync(
        exchange: string.Empty,
        routingKey: QueueNames.TaskQueue,
        mandatory: false,
        basicProperties: new BasicProperties { ContentType = "application/json", Persistent = true },
        body: Encoding.UTF8.GetBytes("{ day-khong-phai-json"));
    Console.WriteLine("Da gui thong diep hong de kiem tra worker.");
    return 0;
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

    await channel.BasicPublishAsync(
        exchange: string.Empty,
        routingKey: QueueNames.TaskQueue,
        mandatory: false,
        basicProperties: properties,
        body: body);
    Console.WriteLine($"[{DateTimeOffset.Now:HH:mm:ss.fff}] Da gui {message.TaskId}: {message.TaskName} ({body.Length} byte)");
}

Console.WriteLine($"Xong. Da dua {count} cong viec vao '{QueueNames.TaskQueue}' tai {hostName}.");
return 0;
