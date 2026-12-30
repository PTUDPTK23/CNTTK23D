using System.Text.Json;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Worker;

// Khop voi JSON ben Server qua ten truong: ticketId, itemCode, quantity
public sealed record MaterialTicket(string TicketId, string ItemCode, int Quantity);

public sealed class MaterialsWorker : BackgroundService
{
    private const string QueueName = "workshop.materials";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        // Worker cung tu khai bao hang doi, nen chay truoc dich vu gRPC van duoc
        await channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: stoppingToken);
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                var ticket = JsonSerializer.Deserialize<MaterialTicket>(delivery.Body.Span, JsonSerializerOptions.Web)
                             ?? throw new JsonException("Noi dung la null.");

                Console.WriteLine($"Cap vat tu: phieu {ticket.TicketId}, mat hang {ticket.ItemCode}, so luong {ticket.Quantity}");

                // Ghi xong moi ack. Worker chet truoc dong nay thi RabbitMQ giao lai phieu.
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
            }
            catch (JsonException ex)
            {
                // requeue=false: bo han thong diep hong. Neu requeue=true no quay lai mai va chan cac phieu sau.
                Console.WriteLine($"Tu choi thong diep sai JSON: {ex.Message}");
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
            }
        };

        await channel.BasicConsumeAsync(QueueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
        Console.WriteLine($"Worker dang cho phieu tren {QueueName}. Nhan Ctrl+C de dung.");

        try { await Task.Delay(Timeout.Infinite, stoppingToken); }
        catch (OperationCanceledException) { /* Ctrl+C: thoat binh thuong */ }
    }
}
