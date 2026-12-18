using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

var malformed = args is ["hong"];
var count = 5;
var taskName = args.Length > 1 ? args[1] : "Cham bai";
var priority = 1;

if (!malformed && (args.Length > 3 ||
    (args.Length > 0 && (!int.TryParse(args[0], out count) || count <= 0)) ||
    string.IsNullOrWhiteSpace(taskName) ||
    (args.Length > 2 && (!int.TryParse(args[2], out priority) || priority is < 1 or > 3))))
{
    Console.Error.WriteLine("Cach dung: MessageSender [so-viec > 0] [ten-viec] [priority 1..3] | hong");
    return 2;
}

var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost"
};

await using var connection = await factory.CreateConnectionAsync("MessageSender");
await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true, true));
await channel.QueueDeclareAsync(QueueNames.TaskQueue, durable: true, exclusive: false, autoDelete: false);

if (malformed)
{
    await PublishAsync("malformed", Encoding.UTF8.GetBytes("{ day-khong-phai-json"));
    Console.WriteLine("Da gui thong diep hong de thu NACK.");
    return 0;
}

for (var i = 0; i < count; i++)
{
    var task = new TaskMessage($"TASK-{i + 1:0000}", $"{taskName} {i + 1}", priority, DateTimeOffset.UtcNow);
    var body = JsonSerializer.SerializeToUtf8Bytes(task);
    await PublishAsync(task.TaskId, body);
    Console.WriteLine($"Da gui {task.TaskId}: {task.TaskName} (uu tien {priority}, {body.Length} byte)");
}

return 0;

async Task PublishAsync(string id, byte[] body)
{
    var properties = new BasicProperties { MessageId = id, ContentType = "application/json", Persistent = true };
    await channel.BasicPublishAsync(string.Empty, QueueNames.TaskQueue, true, properties, body);
}
