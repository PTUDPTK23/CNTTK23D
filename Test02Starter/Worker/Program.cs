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

Console.WriteLine($"[*] Worker dang cho phieu tren '{QueueName}' (autoAck: false)... Nhan Ctrl+C de thoat.");

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (model, ea) =>
{
    var json = Encoding.UTF8.GetString(ea.Body.ToArray());

    try
    {
        var order = JsonSerializer.Deserialize<MealOrderMessage>(json);

        if (order is null || string.IsNullOrWhiteSpace(order.TicketCode))
        {
            throw new JsonException("Thong diep JSON thieu du lieu bat buoc.");
        }

        Console.WriteLine($"[PHIEU MOI] Ma phieu: {order.TicketCode} | Ten doan: {order.TeamName} | So suat an: {order.MealCount}");

        // Ack sau khi xử lý & ghi nhận thành công
        await channel.BasicAckAsync(deliveryTag: ea.DeliveryTag, multiple: false);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[LOI JSON - NACK] Noi dung loi: {json} | Chi tiet: {ex.Message}");

        // Nack với requeue = false để loại bỏ thông điệp lỗi khỏi hàng đợi
        await channel.BasicNackAsync(deliveryTag: ea.DeliveryTag, multiple: false, requeue: false);
    }
};

// Tắt auto-ack (autoAck: false)
await channel.BasicConsumeAsync(queue: QueueName, autoAck: false, consumer: consumer);

Console.ReadLine();

public record MealOrderMessage(string TicketCode, string TeamName, int MealCount);