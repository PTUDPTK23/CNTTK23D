using System.Text.Json;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

public record MealTicket(string TicketId, string GroupName, int Quantity);

public class KitchenWorker : BackgroundService
{
    private const string QueueName = "kitchen.orders";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var ticket = JsonSerializer.Deserialize<MealTicket>(ea.Body.Span)
                    ?? throw new JsonException("Noi dung rong.");

                Console.WriteLine($"Phieu {ticket.TicketId} | Doan: {ticket.GroupName} | So suat: {ticket.Quantity}");
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
            }
            catch (JsonException ex)
            {
                Console.WriteLine($"Tu choi phieu sai JSON: {ex.Message}");
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
            }
        };

        await channel.BasicConsumeAsync(QueueName, autoAck: false, consumer, stoppingToken);
        Console.WriteLine("Worker dang cho phieu...");

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}