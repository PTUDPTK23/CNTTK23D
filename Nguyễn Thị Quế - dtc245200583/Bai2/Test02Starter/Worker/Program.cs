using System.Text.Json;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

if (args.Contains("--publish-invalid-json", StringComparer.OrdinalIgnoreCase))
{
    var factory = new ConnectionFactory { HostName = "localhost" };
    await using var connection = await factory.CreateConnectionAsync();
    await using var channel = await connection.CreateChannelAsync();
    await channel.QueueDeclareAsync(queue: "conference.tickets", durable: true, exclusive: false, autoDelete: false);
    await channel.BasicPublishAsync(exchange: "", routingKey: "conference.tickets", mandatory: true,
        basicProperties: new BasicProperties { ContentType = "application/json" },
        body: Encoding.UTF8.GetBytes("{ this is not valid JSON"));
    Console.WriteLine("Published invalid JSON to conference.tickets.");
    return;
}

using var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices(services => services.AddHostedService<TicketWorker>())
    .Build();
await host.RunAsync();

public sealed class TicketWorker : BackgroundService
{
    private const string QueueName = "conference.tickets";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(queue: QueueName, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                var ticket = JsonSerializer.Deserialize<TicketMessage>(delivery.Body.Span)
                    ?? throw new JsonException("Ticket message is empty.");
                Console.WriteLine($"Ticket code: {ticket.TicketCode} | Organization: {ticket.OrganizationName} | Tickets: {ticket.TicketCount}");
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
            }
            catch (JsonException ex)
            {
                Console.Error.WriteLine($"Invalid JSON; rejecting ticket: {ex.Message}");
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false,
                    cancellationToken: stoppingToken);
            }
        };
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);
        await channel.BasicConsumeAsync(queue: QueueName, autoAck: false, consumer: consumer,
            cancellationToken: stoppingToken);
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private sealed record TicketMessage(string TicketCode, string OrganizationName, int TicketCount);
}