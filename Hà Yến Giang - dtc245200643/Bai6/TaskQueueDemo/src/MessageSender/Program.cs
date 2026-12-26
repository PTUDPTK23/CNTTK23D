
using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

var hostName =
    Environment.GetEnvironmentVariable("RabbitMQ__HostName")
    ?? "localhost";

var factory = new ConnectionFactory
{
    HostName = hostName
};

await using var connection =
    await factory.CreateConnectionAsync("MessageSender");

await using var channel =
    await connection.CreateChannelAsync();

Console.WriteLine("MessageSender da ket noi RabbitMQ!");

await channel.QueueDeclareAsync(
    queue: QueueNames.TaskQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

async Task SendMessage(string taskId, string taskName)
{
    var message = new TaskMessage(
        TaskId: taskId,
        TaskName: taskName,
        Priority: 1,
        CreatedAt: DateTimeOffset.UtcNow);

    var body = Encoding.UTF8.GetBytes(
        JsonSerializer.Serialize(message));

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

    Console.WriteLine(
        $"Da gui: {message.TaskId} - {message.TaskName}");
}

async Task SendBrokenMessage()
{
    var body = Encoding.UTF8.GetBytes(
        "{ day-khong-phai-json");

    var properties = new BasicProperties
    {
        ContentType = "application/json",
        MessageId = "BROKEN-MESSAGE",
        Persistent = true
    };

    await channel.BasicPublishAsync(
        exchange: string.Empty,
        routingKey: QueueNames.TaskQueue,
        mandatory: false,
        basicProperties: properties,
        body: body);

    Console.WriteLine("Da gui thong diep JSON hong!");
}

if (args.Length > 0)
{
    if (args[0].Equals(
        "hong",
        StringComparison.OrdinalIgnoreCase))
    {
        await SendBrokenMessage();
        return;
    }

    if (!int.TryParse(args[0], out var count) || count <= 0)
    {
        Console.WriteLine("So luong thong diep khong hop le!");
        return;
    }

    var taskName = args.Length > 1
        ? args[1]
        : "Cham bai";

    for (int i = 1; i <= count; i++)
    {
        await SendMessage(
            $"TASK-{i:0000}",
            $"{taskName} {i}");
    }

    Console.WriteLine($"Hoan tat! Da gui {count} thong diep.");
}
else
{
    Console.Write("Nhap ten cong viec: ");
    var taskName = Console.ReadLine() ?? "Cham bai";

    Console.Write("Nhap so luong thong diep can gui: ");

    if (!int.TryParse(Console.ReadLine(), out var count)
        || count <= 0)
    {
        Console.WriteLine("So luong khong hop le!");
        return;
    }

    for (int i = 1; i <= count; i++)
    {
        await SendMessage(
            $"TASK-{i:0000}",
            $"{taskName} {i}");
    }

    Console.WriteLine($"Hoan tat! Da gui {count} thong diep.");
}
