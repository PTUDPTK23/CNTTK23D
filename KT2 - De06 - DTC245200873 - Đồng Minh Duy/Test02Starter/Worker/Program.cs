using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text.Json;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<TicketWorker>();
using var host = builder.Build();
await host.RunAsync();

sealed class TicketWorker : BackgroundService
{
    private const string QueueName = "conference.tickets";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = "localhost",
            UserName = "ticketapp",
            Password = "ticketapp"
        };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: false,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            try
            {
                var ticket = JsonSerializer.Deserialize<TicketMessage>(eventArgs.Body.Span);
                if (ticket is null || string.IsNullOrWhiteSpace(ticket.TicketCode) ||
                    string.IsNullOrWhiteSpace(ticket.UnitName) || ticket.TicketCount < 1)
                {
                    throw new JsonException("Nội dung phiếu không hợp lệ.");
                }

                Console.WriteLine(
                    $"Đã nhận phiếu {ticket.TicketCode} | Đơn vị: {ticket.UnitName} | Số vé: {ticket.TicketCount}");

                await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
            }
            catch (JsonException ex)
            {
                Console.Error.WriteLine($"JSON không hợp lệ, loại bỏ phiếu: {ex.Message}");
                await channel.BasicRejectAsync(eventArgs.DeliveryTag, requeue: false, cancellationToken: stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        Console.WriteLine($"Worker đang nghe queue '{QueueName}'. Nhấn Ctrl+C để dừng.");
        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host đang dừng.
        }
    }

    private sealed record TicketMessage(string TicketCode, string UnitName, int TicketCount);
}
