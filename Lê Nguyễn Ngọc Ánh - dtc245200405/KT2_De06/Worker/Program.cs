using System.Text.Json;
using Conference;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<TicketWorker>();
await builder.Build().RunAsync();

sealed class TicketWorker : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(
            cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(
            queue: Ticket.QueueName, durable: true, exclusive: false,
            autoDelete: false, arguments: null, cancellationToken: stoppingToken);

        // Giữ tối đa một phiếu đang chờ xử lý để worker ghi xong rồi mới nhận tiếp.
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            Ticket? ticket;
            try
            {
                ticket = JsonSerializer.Deserialize<Ticket>(delivery.Body.Span);
            }
            catch (JsonException)
            {
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
                return;
            }

            if (ticket is null || string.IsNullOrWhiteSpace(ticket.ReceiptId)
                || string.IsNullOrWhiteSpace(ticket.Organization) || ticket.TicketCount < 1)
            {
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
                return;
            }

            var unit = ticket.Organization.Replace('\r', ' ').Replace('\n', ' ');
            Console.WriteLine($"Mã phiếu: {ticket.ReceiptId} | Đơn vị: {unit} | Số vé: {ticket.TicketCount}");
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        };

        await channel.BasicConsumeAsync(queue: Ticket.QueueName, autoAck: false,
            consumer: consumer, cancellationToken: stoppingToken);
        Console.WriteLine($"Đang nghe {Ticket.QueueName}");
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
