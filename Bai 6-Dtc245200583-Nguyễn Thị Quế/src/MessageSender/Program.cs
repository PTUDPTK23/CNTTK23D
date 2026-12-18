using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
var userName = Environment.GetEnvironmentVariable("RabbitMQ__UserName") ?? "guest";
var password = Environment.GetEnvironmentVariable("RabbitMQ__Password") ?? "guest";
var malformed = args.Length > 0 && args[0].Equals("hong", StringComparison.OrdinalIgnoreCase);
var transient = args.Length > 1 && args[1].Equals("tam-thoi", StringComparison.OrdinalIgnoreCase);
var count = int.TryParse(args.ElementAtOrDefault(0), out var n) ? Math.Clamp(n, 1, 1000) : 5;
var priorityArgIndex = transient ? 2 : 2;
var priority = int.TryParse(args.ElementAtOrDefault(priorityArgIndex), out var p) ? p : 1;
var taskName = args.Length > 1 && !transient ? args[1] : "Cham bai";

if (!malformed && (priority is < 1 or > 3))
{
    Console.Error.WriteLine("Priority chi nhan 1..3.");
    return;
}

var factory = new ConnectionFactory { HostName = hostName, UserName = userName, Password = password };
await using var connection = await factory.CreateConnectionAsync("MessageSender");
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(QueueNames.TaskQueue, durable: true, exclusive: false, autoDelete: false, arguments: null);

if (malformed)
{
    await channel.BasicPublishAsync("", QueueNames.TaskQueue, false,
        new BasicProperties { ContentType = "application/json", Persistent = true },
        Encoding.UTF8.GetBytes("{ day-khong-phai-json"));
    Console.WriteLine("Da gui thong diep JSON hong.");
    return;
}

for (var i = 1; i <= count; i++)
{
    var message = new TaskMessage($"TASK-{DateTime.UtcNow:HHmmss}-{i:0000}", transient ? "tam-thoi" : $"{taskName} {i}", priority, DateTimeOffset.UtcNow);
    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
    await channel.BasicPublishAsync("", QueueNames.TaskQueue, false,
        new BasicProperties { ContentType = "application/json", MessageId = message.TaskId, Persistent = true }, body);
    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Da gui {message.TaskId}: {message.TaskName}, priority={priority} ({body.Length} byte)");
}
Console.WriteLine($"Xong. Da dua {count} cong viec vao '{QueueNames.TaskQueue}' tai {hostName}.");
