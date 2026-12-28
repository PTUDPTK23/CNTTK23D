using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text.Json;

var factory = new ConnectionFactory
{
    HostName = "localhost"
};

await using var connection =
    await factory.CreateConnectionAsync();

await using var channel =
    await connection.CreateChannelAsync();

await channel.QueueDeclareAsync(
    queue: "kitchen.orders",
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

var consumer = new AsyncEventingBasicConsumer(channel);

consumer.ReceivedAsync += async (sender, delivery) =>
{
    try
    {
        var order = JsonSerializer.Deserialize<MealOrder>(
            delivery.Body.Span);

        if (order is null)
            throw new JsonException("Phiếu rỗng.");

        Console.WriteLine(
            $"Mã phiếu: {order.TicketId} | " +
            $"Đoàn: {order.GroupName} | " +
            $"Số suất: {order.MealCount}");

        await channel.BasicAckAsync(
            delivery.DeliveryTag,
            multiple: false);
    }
    catch (JsonException)
    {
        Console.WriteLine("JSON không hợp lệ.");

        await channel.BasicNackAsync(
            delivery.DeliveryTag,
            multiple: false,
            requeue: false);
    }
};

await channel.BasicConsumeAsync(
    queue: "kitchen.orders",
    autoAck: false,
    consumer: consumer);

Console.WriteLine("Worker đang chờ phiếu...");

await Task.Delay(Timeout.Infinite);

public record MealOrder(
    string TicketId,
    string GroupName,
    int MealCount);