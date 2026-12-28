using System.Text.Json;
using Conference;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Worker;

public sealed class TicketWorker : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { HostName = "127.0.0.1" };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await TicketMessage.DeclareQueueAsync(channel, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                var ticket = JsonSerializer.Deserialize<TicketMessage>(delivery.Body.Span);
                if (ticket is null || string.IsNullOrWhiteSpace(ticket.TicketId)
                    || string.IsNullOrWhiteSpace(ticket.Organization) || ticket.TicketCount < 1)
                    throw new JsonException("Thiếu hoặc sai dữ liệu phiếu.");

                Console.WriteLine($"Mã phiếu: {ticket.TicketId} | Đơn vị: {ticket.Organization} | Số vé: {ticket.TicketCount}");
            }
            catch (JsonException ex)
            {
                Console.Error.WriteLine($"Từ chối JSON không hợp lệ: {ex.Message}");
                await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false);
                return;
            }

            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        };

        await channel.BasicConsumeAsync(queue: TicketMessage.QueueName, autoAck: false,
            consumer: consumer, cancellationToken: stoppingToken);
        Console.WriteLine($"Đang chờ phiếu trên {TicketMessage.QueueName}...");
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
