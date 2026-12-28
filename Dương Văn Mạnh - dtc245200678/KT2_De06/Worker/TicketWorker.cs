using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Worker.Models;

namespace Worker;

public sealed class TicketWorker : BackgroundService
{
    public const string QueueName = "conference.tickets";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly string _hostName;

    public TicketWorker(IConfiguration configuration)
    {
        _hostName = configuration["RabbitMQ:HostName"] ?? "localhost";
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _hostName
        };

        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var rawJson = Encoding.UTF8.GetString(ea.Body.Span);

            try
            {
                var ticket = JsonSerializer.Deserialize<TicketMessage>(rawJson, JsonOptions);
                if (ticket is null
                    || string.IsNullOrWhiteSpace(ticket.TicketCode)
                    || string.IsNullOrWhiteSpace(ticket.UnitName)
                    || ticket.TicketCount < 1)
                {
                    Console.WriteLine($"[Từ chối] Dữ liệu phiếu không hợp lệ: {rawJson}");
                    await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
                    return;
                }

                Console.WriteLine($"Mã phiếu: {ticket.TicketCode} | Đơn vị: {ticket.UnitName} | Số vé: {ticket.TicketCount}");
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
            }
            catch (JsonException ex)
            {
                Console.WriteLine($"[Từ chối] JSON sai cú pháp ({ex.Message}): {rawJson}");
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
            }
        };

        await channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        Console.WriteLine($"Worker đang lắng nghe hàng đợi '{QueueName}'...");

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Graceful shutdown
        }
    }
}
