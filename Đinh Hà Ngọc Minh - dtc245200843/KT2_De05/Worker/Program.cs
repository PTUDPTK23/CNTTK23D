using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

const string QueueName = "kitchen.orders";

var factory = new ConnectionFactory { HostName = "localhost" };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.QueueDeclareAsync(
    queue: QueueName,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

Console.WriteLine($"[*] Đang lắng nghe hàng đợi '{QueueName}'. Nhấn Enter để thoát...");

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (sender, ea) =>
{
    var json = Encoding.UTF8.GetString(ea.Body.ToArray());

    try
    {
        var order = JsonSerializer.Deserialize<MealOrderMessage>(json);
        if (order is null || string.IsNullOrWhiteSpace(order.TicketId))
        {
            throw new JsonException("Nội dung phiếu không hợp lệ.");
        }

        Console.WriteLine($"[Phiếu] Mã: {order.TicketId} | Đoàn: {order.GroupName} | Số suất: {order.MealCount}");
        await channel.BasicAckAsync(deliveryTag: ea.DeliveryTag, multiple: false);
    }
    catch (JsonException ex)
    {
        Console.WriteLine($"[Lỗi JSON] Từ chối thông điệp (requeue=false): {ex.Message}");
        await channel.BasicRejectAsync(deliveryTag: ea.DeliveryTag, requeue: false);
    }
};

await channel.BasicConsumeAsync(
    queue: QueueName,
    autoAck: false,
    consumer: consumer);

Console.ReadLine();

record MealOrderMessage(string TicketId, string GroupName, int MealCount);
