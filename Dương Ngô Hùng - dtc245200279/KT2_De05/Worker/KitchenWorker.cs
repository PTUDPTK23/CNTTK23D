using System.Text.Json;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Worker;

public record MealOrder(string TicketId, string GroupName, int MealCount);

public class KitchenWorker : BackgroundService
{
    private const string QueueName = "kitchen.orders";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        // Worker cũng khai báo hàng đợi (cùng tham số với dịch vụ) để có thể khởi động trước.
        await channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, message) =>
        {
            try
            {
                // Strict: thiếu trường hoặc trường null cũng ném JsonException.
                var order = JsonSerializer.Deserialize<MealOrder>(message.Body.Span, JsonSerializerOptions.Strict)
                    ?? throw new JsonException("Nội dung phiếu là null.");
                Console.WriteLine($"Phiếu {order.TicketId}: đoàn {order.GroupName}, {order.MealCount} suất ăn");
            }
            catch (JsonException ex)
            {
                Console.Error.WriteLine($"Từ chối thông điệp không hợp lệ: {ex.Message}");
                await channel.BasicNackAsync(message.DeliveryTag, multiple: false, requeue: false);
                return;
            }

            await channel.BasicAckAsync(message.DeliveryTag, multiple: false);
        };

        await channel.BasicConsumeAsync(QueueName, autoAck: false, consumer, stoppingToken);
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
