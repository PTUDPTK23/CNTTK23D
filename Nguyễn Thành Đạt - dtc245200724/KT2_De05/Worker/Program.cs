using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var factory = new ConnectionFactory { HostName = "localhost" };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync("kitchen.orders", durable: true, exclusive: false, autoDelete: false);
await channel.BasicQosAsync(0, 1, global: false);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    try
    {
        var json = Encoding.UTF8.GetString(ea.Body.ToArray());
        var ticket = JsonSerializer.Deserialize<MealTicket>(json)
            ?? throw new JsonException("Nội dung phiếu rỗng.");
        if (string.IsNullOrWhiteSpace(ticket.TicketId) || string.IsNullOrWhiteSpace(ticket.GroupName) || ticket.MealCount < 1)
            throw new JsonException("Thiếu dữ liệu phiếu hợp lệ.");

        Console.WriteLine($"Phiếu {ticket.TicketId}: đoàn {ticket.GroupName}, {ticket.MealCount} suất ăn.");
        await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
    }
    catch (JsonException ex)
    {
        Console.Error.WriteLine($"Phiếu JSON không hợp lệ: {ex.Message}; từ chối, không đưa lại hàng đợi.");
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
    }
};

await channel.BasicConsumeAsync("kitchen.orders", autoAck: false, consumer);
Console.WriteLine("Worker đang nghe hàng đợi kitchen.orders. Nhấn Ctrl+C để dừng.");
await Task.Delay(Timeout.Infinite);

public sealed record MealTicket(string TicketId, string GroupName, int MealCount);
