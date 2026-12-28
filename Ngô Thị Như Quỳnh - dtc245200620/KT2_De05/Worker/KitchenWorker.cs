using System.Text.Json;
using Kitchen.Messaging;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Kitchen.Worker;

internal sealed class KitchenWorker : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(MealOrder.QueueName, durable: true, exclusive: false,
            autoDelete: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += (_, delivery) =>
        {
            var order = JsonSerializer.Deserialize<MealOrder>(delivery.Body.Span);
            if (order is not null)
            {
                var groupName = order.GroupName.ReplaceLineEndings(" ");
                Console.WriteLine($"Mã phiếu: {order.TicketCode} | Tên đoàn: {groupName} | Số suất ăn: {order.MealCount}");
            }

            return Task.CompletedTask;
        };

        await channel.BasicConsumeAsync(MealOrder.QueueName, autoAck: true, consumer,
            cancellationToken: stoppingToken);
        Console.WriteLine($"Đang nhận phiếu từ {MealOrder.QueueName}.");
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
