using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

var malformed = args.FirstOrDefault() == "hong";
var count = malformed ? 1 : args.Length > 0 && int.TryParse(args[0], out var number) ? number : 5;
var name = args.ElementAtOrDefault(1) ?? "Cham bai";
var priority = args.Length > 2 && int.TryParse(args[2], out var value) ? value : 1;
if (count is < 1 or > 100 || priority is < 1 or > 3)
{
    Console.WriteLine("So viec 1..100; priority 1..3.");
    return;
}

var factory = new ConnectionFactory { HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost" };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true));
await channel.QueueDeclareAsync(QueueNames.TaskQueue, durable: true, exclusive: false, autoDelete: false);

for (var i = 1; i <= count; i++)
{
    var message = new TaskMessage($"TASK-{i:0000}", $"{name} {i}", priority, DateTimeOffset.UtcNow);
    var body = Encoding.UTF8.GetBytes(malformed ? "{ day-khong-phai-json" : JsonSerializer.Serialize(message));
    var props = new BasicProperties { ContentType = "application/json", MessageId = message.TaskId, Persistent = true };
    await channel.BasicPublishAsync(exchange: string.Empty, routingKey: QueueNames.TaskQueue, mandatory: true, basicProperties: props, body: body);
    Console.WriteLine($"Da gui {message.TaskId}: {message.TaskName}, priority={priority} ({body.Length} byte)");
}
Console.WriteLine($"Xong. Da dua {count} viec vao {QueueNames.TaskQueue}.");
