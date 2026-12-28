using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var factory = new ConnectionFactory { HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost" };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync("meal.orders", ExchangeType.Direct, durable: true);
await channel.QueueDeclareAsync("kitchen.orders", durable: true, exclusive: false, autoDelete: false);
await channel.QueueBindAsync("kitchen.orders", "meal.orders", "meal.order");
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    try
    {
        var json = Encoding.UTF8.GetString(ea.Body.ToArray());
        var order = JsonSerializer.Deserialize<MealOrder>(json);
        if (order is null) throw new JsonException("Phiếu không hợp lệ.");
        Console.WriteLine($"Phiếu {order.Id} | Đội: {order.TeamName} | Số suất: {order.Meals}");
        await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Không xử lý được phiếu: {ex.Message}");
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
    }
};
await channel.BasicQosAsync(0, 1, global: false);
await channel.BasicConsumeAsync("kitchen.orders", autoAck: false, consumer);
Console.WriteLine("Worker đang nghe queue kitchen.orders. Nhấn Ctrl+C để dừng.");
await Task.Delay(Timeout.Infinite);

public sealed record MealOrder(string Id, string TeamName, int Meals);
