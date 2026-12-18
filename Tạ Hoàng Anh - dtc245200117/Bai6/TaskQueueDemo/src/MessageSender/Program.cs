using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

var count = 5;
if (args.Length > 0)
{
    if (!int.TryParse(args[0], out count) || count <= 0)
    {
        Console.Error.WriteLine("args[0] must be a positive integer.");
        return 1;
    }
}

var baseName = args.Length > 1 && !string.IsNullOrWhiteSpace(args[1])
    ? args[1]
    : "Cham bai";

var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName");
if (string.IsNullOrWhiteSpace(hostName))
{
    hostName = "localhost";
}

var factory = new ConnectionFactory
{
    HostName = hostName
};

await using var connection = await factory.CreateConnectionAsync("MessageSender");
await using var channel = await connection.CreateChannelAsync();

await channel.QueueDeclareAsync(
    queue: QueueNames.TaskQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

for (var i = 1; i <= count; i++)
{
    var taskId = $"TASK-{i:0000}";
    var taskName = $"{baseName} {i}";
    var message = new TaskMessage(taskId, taskName, 1, DateTimeOffset.UtcNow);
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

    Console.WriteLine($"Sent {message.TaskId} | {message.TaskName} | {body.Length} bytes | {message.CreatedAt:O}");
}

Console.WriteLine($"Total sent: {count}");
return 0;
