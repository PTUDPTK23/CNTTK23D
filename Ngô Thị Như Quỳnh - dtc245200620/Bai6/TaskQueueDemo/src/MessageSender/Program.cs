using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
var sendBroken = args.Length == 1 && args[0] == "hong";
var count = sendBroken ? 1 : 5;
if (args.Length > 2 || (!sendBroken && args.Length > 0 &&
    (!int.TryParse(args[0], out count) || count <= 0)))
{
    Console.Error.WriteLine("Cách dùng: MessageSender [số việc] [tên việc] hoặc MessageSender hong");
    return 1;
}

var taskName = args.Length > 1 ? args[1] : "Cham bai";
var factory = new ConnectionFactory { HostName = hostName };
try
{
    await using var connection = await factory.CreateConnectionAsync("MessageSender");
    await using var channel = await connection.CreateChannelAsync();
    await channel.QueueDeclareAsync(queue: QueueNames.TaskQueue, durable: true,
        exclusive: false, autoDelete: false, arguments: null);

    for (var i = 1; i <= count; i++)
    {
        var message = new TaskMessage(
            TaskId: $"TASK-{i:0000}", TaskName: $"{taskName} {i}",
            Priority: 1, CreatedAt: DateTimeOffset.UtcNow);
        var json = sendBroken ? "{ day-khong-phai-json" : JsonSerializer.Serialize(message);
        var body = Encoding.UTF8.GetBytes(json);
        var properties = new BasicProperties
        {
            ContentType = "application/json",
            MessageId = message.TaskId,
            Persistent = true
        };
        await channel.BasicPublishAsync(exchange: string.Empty, routingKey: QueueNames.TaskQueue,
            mandatory: false, basicProperties: properties, body: body);

        var name = sendBroken ? "JSON hỏng" : message.TaskName;
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Đã gửi {message.TaskId}: {name} ({body.Length} byte)");
    }
    Console.WriteLine($"Đã đưa {count} việc vào '{QueueNames.TaskQueue}' tại {hostName}.");
    return 0;
}
catch (BrokerUnreachableException ex)
{
    Console.Error.WriteLine($"BrokerUnreachableException: Không kết nối được RabbitMQ tại {hostName}. {ex.Message}");
    return 2;
}
catch (OperationInterruptedException ex)
{
    Console.Error.WriteLine(ex.Message);
    return 3;
}