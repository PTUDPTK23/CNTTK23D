using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Test02Starter.Contracts;

public sealed class TicketsWorker(ILogger<TicketsWorker> logger) : BackgroundService
{
    private const string QueueName = "conference.tickets";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(
            cancellationToken: stoppingToken);

        // The worker may start before the gRPC service, so it declares the same queue too.
        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            TicketEnvelope? ticket;
            try
            {
                ticket = JsonSerializer.Deserialize<TicketEnvelope>(
                    eventArgs.Body.Span,
                    JsonOptions);

                if (ticket is null ||
                    string.IsNullOrWhiteSpace(ticket.TicketId) ||
                    string.IsNullOrWhiteSpace(ticket.OrganizationName) ||
                    ticket.TicketCount < 1)
                {
                    throw new JsonException("Thông điệp vé thiếu dữ liệu hợp lệ.");
                }
            }
            catch (JsonException exception)
            {
                logger.LogError(exception, "Từ chối thông điệp vé sai định dạng.");
                await channel.BasicNackAsync(
                    eventArgs.DeliveryTag,
                    multiple: false,
                    requeue: false,
                    cancellationToken: stoppingToken);
                return;
            }

            Console.WriteLine(
                $"Mã phiếu: {ticket.TicketId} | Đơn vị: {ticket.OrganizationName} | Số vé: {ticket.TicketCount}");

            await channel.BasicAckAsync(
                eventArgs.DeliveryTag,
                multiple: false,
                cancellationToken: stoppingToken);
        };

        await channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation("Worker đang nghe hàng đợi {QueueName}.", QueueName);

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host shutdown is expected; disposing the channel closes the consumer.
        }
    }
}
