using System.Text.Json;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

public record Ticket(string TicketCode, string Organization, int Quantity);

public class TicketWorker : BackgroundService
{
    private const string QueueName = "conference.tickets";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Câu 7: kết nối và tự khai báo hàng đợi nên chạy được trước dịch vụ gRPC
        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(queue: QueueName, durable: true, exclusive: false,
            autoDelete: false, arguments: null, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                // Câu 8: giải mã JSON và ghi một dòng cho mỗi phiếu
                var ticket = JsonSerializer.Deserialize<Ticket>(delivery.Body.Span)
                    ?? throw new JsonException("Thông điệp rỗng.");

                Console.WriteLine(
                    $"Mã phiếu: {ticket.TicketCode} | Đơn vị: {ticket.Organization} | Số vé: {ticket.Quantity}");

                // Câu 10: chỉ ack sau khi đã ghi xong
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
            }
            catch (JsonException ex)
            {
                // Câu 10: JSON sai thì từ chối, không đưa lại vào hàng đợi
                Console.WriteLine($"JSON không hợp lệ: {ex.Message}");
                await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false);
            }
        };

        await channel.BasicConsumeAsync(queue: QueueName, autoAck: false, consumer: consumer,
            cancellationToken: stoppingToken);

        Console.WriteLine($"Đang chờ phiếu trên {QueueName}. Nhấn Ctrl+C để dừng.");
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
