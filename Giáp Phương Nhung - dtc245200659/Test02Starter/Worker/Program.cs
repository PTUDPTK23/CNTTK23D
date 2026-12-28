using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<KitchenConsumer>();
using var host = builder.Build();
host.Run();

public record MealTicket(string TicketId, string GroupName, int MealCount);

public class KitchenConsumer : BackgroundService
{
    private const string QueueName = "kitchen.orders";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(
            cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(queue: QueueName, durable: true,
            exclusive: false, autoDelete: false, arguments: null,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var ticket = JsonSerializer.Deserialize<MealTicket>(ea.Body.Span)!;
            Console.WriteLine($"Phieu {ticket.TicketId} | Doan: {ticket.GroupName} | So suat: {ticket.MealCount}");
            await Task.CompletedTask;
        };

        await channel.BasicConsumeAsync(queue: QueueName, autoAck: true,
            consumer: consumer, cancellationToken: stoppingToken);
        Console.WriteLine("Worker dang cho phieu.");
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
