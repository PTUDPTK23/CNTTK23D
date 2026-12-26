using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

bool malformed = args.Length == 1 && args[0] == "hong";
int count = 5, priority = 1;
string taskName = args.Length > 1 ? args[1] : "Cham bai";
if (!malformed && (args.Length > 3 ||
    (args.Length > 0 && (!int.TryParse(args[0], out count) || count <= 0)) ||
    string.IsNullOrWhiteSpace(taskName) ||
    (args.Length > 2 && (!int.TryParse(args[2], out priority) || priority is < 1 or > 3))))
{
    Console.Error.WriteLine("Cach dung: MessageSender [so-viec-duong] [ten-viec] [uu-tien 1-3] | hong");
    return 2;
}
if (malformed) count = 1;

var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
try
{
    var factory = new ConnectionFactory { HostName = hostName };
    await using var connection = await factory.CreateConnectionAsync("MessageSender");
    await using var channel = await connection.CreateChannelAsync();
    await channel.QueueDeclareAsync(QueueNames.TaskQueue, durable: true, exclusive: false, autoDelete: false, arguments: null);
    for (int i = 1; i <= count; i++)
    {
        var message = new TaskMessage($"TASK-{i:0000}", $"{taskName} {i}", priority, DateTimeOffset.UtcNow);
        var body = Encoding.UTF8.GetBytes(malformed ? "{ day-khong-phai-json" : JsonSerializer.Serialize(message));
        var properties = new BasicProperties
        {
            ContentType = "application/json",
            MessageId = message.TaskId,
            Persistent = true
        };
        await channel.BasicPublishAsync(exchange: string.Empty, routingKey: QueueNames.TaskQueue,
            mandatory: false, basicProperties: properties, body: body);
        Console.WriteLine($"Da gui {message.TaskId}: {(malformed ? "JSON HONG" : message.TaskName)} (uu tien {priority}, {body.Length} byte)");
    }
    Console.WriteLine($"Xong. Da dua {count} cong viec vao '{QueueNames.TaskQueue}' tai {hostName}. Khong cho ai xu ly!");
    return 0;
}
catch (BrokerUnreachableException ex)
{
    Console.Error.WriteLine($"Khong ket noi duoc RabbitMQ tai {hostName}: {ex.Message}");
    return 1;
}
