using System.Text.Json;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Worker;

public record TicketMessage(string TicketCode, string Organization, int Quantity);

public class TicketConsumer : BackgroundService
{
    private const string QueueName = "conference.tickets";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(
            cancellationToken: stoppingToken);

       
        await channel.QueueDeclareAsync(
            queue: QueueName, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
              
                var ticket = JsonSerializer.Deserialize<TicketMessage>(ea.Body.Span)
                    ?? throw new JsonException("nội dung phiếu rỗng");

                Console.WriteLine(
                    $"Phiếu {ticket.TicketCode} - Đơn vị: {ticket.Organization} - Số vé: {ticket.Quantity}");

                
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
            }
            catch (JsonException ex)
            {
                
                Console.WriteLine($" thông điệp sai JSON: {ex.Message}");
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
            }
        };

        await channel.BasicConsumeAsync(
            queue: QueueName, autoAck: false, consumer: consumer,
            cancellationToken: stoppingToken);

        
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
