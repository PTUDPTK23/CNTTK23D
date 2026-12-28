using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

Console.OutputEncoding = Encoding.UTF8;

const string QueueName = "kitchen.orders";
var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

var factory = new ConnectionFactory { HostName = "localhost" };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.QueueDeclareAsync(
    queue: QueueName,
    durable: false,
    exclusive: false,
    autoDelete: false,
    arguments: null);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += (model, ea) =>
{
    var json = Encoding.UTF8.GetString(ea.Body.ToArray());
    var order = JsonSerializer.Deserialize<MealOrderMessage>(json, jsonOptions);

    if (order is not null)
    {
        Console.WriteLine(
            $"[WORKER] Mã phiếu: {order.TicketId} | Đoàn: {order.GroupName} | Số suất ăn: {order.MealCount}");
    }

    return Task.CompletedTask;
};

await channel.BasicConsumeAsync(
    queue: QueueName,
    autoAck: true,
    consumer: consumer);

Console.WriteLine($"Worker đang lắng nghe hàng đợi '{QueueName}'. Nhấn Enter để thoát...");
Console.ReadLine();

record MealOrderMessage(string TicketId, string GroupName, int MealCount);