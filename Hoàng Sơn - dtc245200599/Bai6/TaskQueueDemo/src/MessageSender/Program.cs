using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

var count = 5;
var sendMalformed = args.Length == 1 && args[0].Equals("hong", StringComparison.OrdinalIgnoreCase);
if (!sendMalformed && args.Length > 0 && (!int.TryParse(args[0], out count) || count < 1))
{
    Console.Error.WriteLine("So cong viec phai la so nguyen duong.");
    return 1;
}

var taskName = args.Length > 1 ? args[1] : "Cham bai";
var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName")
    ?? "localhost";

var factory = new ConnectionFactory { HostName = hostName };

await using var connection = await factory.CreateConnectionAsync("MessageSender");
await using var channel = await connection.CreateChannelAsync();

Console.WriteLine($"Ket noi RabbitMQ thanh cong tai {connection.Endpoint.HostName}:{connection.Endpoint.Port}.");
Console.WriteLine($"Da mo channel {channel.ChannelNumber}.");

await channel.QueueDeclareAsync(
    queue: QueueNames.TaskQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

Console.WriteLine($"Da khai bao hang doi '{QueueNames.TaskQueue}' (durable: true).");

if (sendMalformed)
{
    await channel.BasicPublishAsync(
        exchange: string.Empty,
        routingKey: QueueNames.TaskQueue,
        mandatory: false,
        basicProperties: new BasicProperties { ContentType = "application/json", Persistent = true },
        body: Encoding.UTF8.GetBytes("{ day-khong-phai-json"));
    Console.WriteLine("Da gui thong diep JSON hong de kiem tra NACK.");
    return 0;
}

for (var i = 0; i < count; i++)
{
    var taskNumber = i + 1;
    var message = new TaskMessage(
        TaskId: $"TASK-{taskNumber:0000}",
        TaskName: $"{taskName} {taskNumber}",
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

    Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Da gui {message.TaskId}: {message.TaskName} ({body.Length} byte)");
}

Console.WriteLine($"Xong. Da dua {count} cong viec vao '{QueueNames.TaskQueue}' tai {hostName}.");
return 0;
