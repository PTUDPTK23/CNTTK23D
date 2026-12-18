using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

var broken = args.Length > 0 && args[0].Equals("hong", StringComparison.OrdinalIgnoreCase);
var count = 5;
var priority = 1;
if ((!broken && args.Length > 0 && (!int.TryParse(args[0], out count) || count < 1)) ||
    (args.Length > 2 && (!int.TryParse(args[2], out priority) || priority is < 1 or > 3)))
{
    Console.WriteLine("Cach dung: MessageSender [so-luong] [ten-viec] [priority 1..3] | hong");
    return;
}
var taskName = args.Length > 1 ? args[1] : "Cham bai";
var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
var factory = new ConnectionFactory { HostName = hostName };
try
{
    await using var connection = await factory.CreateConnectionAsync("MessageSender");
    await using var channel = await connection.CreateChannelAsync(
        new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true));
    await channel.QueueDeclareAsync(QueueNames.TaskQueue, durable: true, exclusive: false,
        autoDelete: false, arguments: null);

    if (broken)
    {
        await channel.BasicPublishAsync(string.Empty, QueueNames.TaskQueue, true,
            new BasicProperties { ContentType = "application/json", Persistent = true },
            Encoding.UTF8.GetBytes("{ day-khong-phai-json"));
        Console.WriteLine("Da gui thong diep hong.");
        return;
    }

    for (int i = 1; i <= count; i++)
    {
        var task = new TaskMessage($"TASK-{i:0000}", $"{taskName} {i}", priority, DateTimeOffset.UtcNow);
        var body = JsonSerializer.SerializeToUtf8Bytes(task);
        var props = new BasicProperties { ContentType = "application/json", MessageId = task.TaskId, Persistent = true };
        await channel.BasicPublishAsync(string.Empty, QueueNames.TaskQueue, true, props, body);
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Da gui {task.TaskId}: {task.TaskName} (priority={priority}, {body.Length} byte)");
    }
    Console.WriteLine($"Xong. Da dua {count} cong viec vao '{QueueNames.TaskQueue}' tai {hostName}. Khong cho ai xu ly!");
}
catch (Exception ex)
{
    Console.Error.WriteLine($"{ex.GetType().Name}: {ex.Message}");
    Environment.ExitCode = 1;
}
