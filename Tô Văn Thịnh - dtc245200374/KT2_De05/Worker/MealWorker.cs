using Microsoft.Extensions.Hosting;
using Test02.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text.Json;

namespace Worker;

public sealed class MealWorker(ConnectionFactory factory) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(QueueNames.KitchenOrders, durable: true,
            exclusive: false, autoDelete: false, arguments: null, cancellationToken: stoppingToken);
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            MealOrder? order;
            try
            {
                order = JsonSerializer.Deserialize<MealOrder>(ea.Body.Span);
            }
            catch (JsonException)
            {
                order = null;
            }

            if (order is null || string.IsNullOrWhiteSpace(order.TicketId)
                || string.IsNullOrWhiteSpace(order.GroupName) || order.MealCount < 1)
            {
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
                return;
            }

            var groupName = order.GroupName.Replace('\r', ' ').Replace('\n', ' ');
            Console.WriteLine($"Mã phiếu: {order.TicketId} | Tên đoàn: {groupName} | Số suất ăn: {order.MealCount}");
            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
        };

        await channel.BasicConsumeAsync(QueueNames.KitchenOrders, autoAck: false,
            consumer: consumer, cancellationToken: stoppingToken);
        Console.WriteLine($"Đang chờ phiếu trên {QueueNames.KitchenOrders}...");
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
