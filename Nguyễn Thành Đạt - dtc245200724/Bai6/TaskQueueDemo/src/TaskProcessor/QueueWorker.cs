using System.Text.Json;
using Messaging.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

public sealed class QueueWorker(IConfiguration config, ILogger<QueueWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var name = config["Worker:Name"] ?? "W1";
        var delay = config.GetValue("Worker:DelaySeconds", 2);
        var prefetch = config.GetValue<ushort>("Worker:PrefetchCount", 1);
        ArgumentOutOfRangeException.ThrowIfNegative(delay);
        ArgumentOutOfRangeException.ThrowIfZero(prefetch);

        var completed = 0;
        var rejected = 0;
        var factory = new ConnectionFactory
        {
            HostName = config["RabbitMQ:HostName"] ?? "localhost",
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
        };

        await using var connection = await factory.CreateConnectionAsync(name, stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(QueueNames.TaskQueue, durable: true, exclusive: false,
            autoDelete: false, cancellationToken: stoppingToken);
        await channel.BasicQosAsync(0, prefetch, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            TaskMessage? task;
            try
            {
                task = JsonSerializer.Deserialize<TaskMessage>(delivery.Body.Span);
            }
            catch (JsonException)
            {
                task = null;
            }

            if (task is null || string.IsNullOrWhiteSpace(task.TaskId) ||
                string.IsNullOrWhiteSpace(task.TaskName) || task.Priority is < 1 or > 3)
            {
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
                logger.LogWarning("[{Worker}] Thong diep hong, NACK requeue=false ({Count})", name, ++rejected);
                return;
            }

            if (task.TaskName.StartsWith("tam-thoi ", StringComparison.OrdinalIgnoreCase) && !delivery.Redelivered)
            {
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true);
                logger.LogWarning("[{Worker}] {TaskId} loi tam thoi, NACK requeue=true ({Count})",
                    name, task.TaskId, ++rejected);
                return;
            }

            var seconds = task.Priority == 3 ? 1 : delay;
            logger.LogInformation("[{Worker}] Nhan {TaskId}: {TaskName} (uu tien {Priority}){Redelivery}, xu ly {Seconds}s",
                name, task.TaskId, task.TaskName, task.Priority, delivery.Redelivered ? " GIAO LAI" : "", seconds);

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(seconds), stoppingToken);
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
                logger.LogInformation("[{Worker}] Xong {TaskId}, ACK. Tong da xu ly: {Count}",
                    name, task.TaskId, ++completed);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Closing the channel returns the unfinished delivery to RabbitMQ.
            }
        };

        await channel.BasicConsumeAsync(QueueNames.TaskQueue, autoAck: false, consumer: consumer,
            cancellationToken: stoppingToken);
        logger.LogInformation("[{Worker}] Dang lang nghe {Queue}", name, QueueNames.TaskQueue);
        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            await channel.CloseAsync();
            logger.LogInformation("[{Worker}] Da xu ly {Completed}, NACK {Rejected}", name, completed, rejected);
        }
    }
}
