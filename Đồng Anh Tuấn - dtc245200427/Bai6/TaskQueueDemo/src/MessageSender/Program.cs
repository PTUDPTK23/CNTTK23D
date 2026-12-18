using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

var sendInvalid = args.Length == 1 && args[0].Equals("hong", StringComparison.OrdinalIgnoreCase);
var count = 5;
if (!sendInvalid && (args.Length > 2 || (args.Length > 0 && (!int.TryParse(args[0], out count) || count <= 0))))
{
    Console.Error.WriteLine("Cach dung: MessageSender [so-viec [ten-viec]] | hong");
    return 2;
}

var taskName = args.Length > 1 ? args[1] : "Cham bai";
var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
var factory = new ConnectionFactory { HostName = hostName };
await using var connection = await factory.CreateConnectionAsync("MessageSender");
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(QueueNames.TaskQueue, durable: true, exclusive: false, autoDelete: false, arguments: null);

if (sendInvalid)
{
    await PublishAsync(Guid.NewGuid().ToString(), Encoding.UTF8.GetBytes("{ day-khong-phai-json"));
    Console.WriteLine("Da gui thong diep hong.");
    return 0;
}

for (var i = 1; i <= count; i++)
{
    var message = new TaskMessage($"TASK-{i:0000}", $"{taskName} {i}", 1, DateTimeOffset.UtcNow);
    var body = JsonSerializer.SerializeToUtf8Bytes(message);
    await PublishAsync(message.TaskId, body);
    Console.WriteLine($"[{DateTimeOffset.Now:HH:mm:ss.fff}] Da gui {message.TaskId}: {message.TaskName} ({body.Length} byte)");
}

Console.WriteLine($"Xong. Da dua {count} cong viec vao '{QueueNames.TaskQueue}' tai {hostName}. Khong cho ai xu ly!");
return 0;

async Task PublishAsync(string messageId, byte[] body)
{
    var properties = new BasicProperties
    {
        ContentType = "application/json",
        MessageId = messageId,
        Persistent = true
    };
    await channel.BasicPublishAsync(string.Empty, QueueNames.TaskQueue, mandatory: false, properties, body);
}
