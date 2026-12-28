using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskProcessor;

public sealed class QueueWorker(
    IConnection connection,
    IConfiguration configuration,
    ILogger<QueueWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var workerName = configuration["Worker:Name"] ?? "W1";
        var delay = TimeSpan.FromSeconds(configuration.GetValue("Worker:DelaySeconds", 2));
        var prefetchCount = configuration.GetValue<ushort>("Worker:PrefetchCount", 1);

        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(
            queue: QueueNames.TaskQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);
        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: prefetchCount,
            global: false,
            cancellationToken: stoppingToken);

        var processed = 0;
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            TaskMessage? task;
            try
            {
                task = JsonSerializer.Deserialize<TaskMessage>(delivery.Body.Span);
                if (task is null || string.IsNullOrWhiteSpace(task.TaskId) || string.IsNullOrWhiteSpace(task.TaskName))
                {
                    throw new JsonException("Missing task identity or name.");
                }
            }
            catch (JsonException ex)
            {
                await channel.BasicNackAsync(
                    delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                logger.LogWarning("[{Worker}] Thong diep hong -> nack, requeue=false: {Error}", workerName, ex.Message);
                return;
            }

            if (!delivery.Redelivered && task.TaskName.StartsWith("tam-thoi ", StringComparison.OrdinalIgnoreCase))
            {
                logger.LogWarning("[{Worker}] {TaskId} loi tam thoi -> nack, requeue=true", workerName, task.TaskId);
                await channel.BasicNackAsync(
                    delivery.DeliveryTag, multiple: false, requeue: true, cancellationToken: stoppingToken);
                return;
            }

            logger.LogInformation(
                "[{Worker}] Nhan {TaskId}: {TaskName}{Redelivery} -> dang xu ly {Delay}s",
                workerName, task.TaskId, task.TaskName, delivery.Redelivered ? " (GIAO LAI)" : "", delay.TotalSeconds);

            try
            {
                await Task.Delay(delay, stoppingToken);
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                logger.LogInformation(
                    "[{Worker}] Xong {TaskId} -> ack. Tong da xu ly: {Count}", workerName, task.TaskId, ++processed);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // An unfinished delivery returns to the queue when its channel closes.
            }
        };

        await channel.BasicConsumeAsync(
            QueueNames.TaskQueue, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
        logger.LogInformation(
            "[{Worker}] Dang nghe {Queue}, prefetch={Prefetch}, delay={Delay}s",
            workerName, QueueNames.TaskQueue, prefetchCount, delay.TotalSeconds);
        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Dispose the channel so RabbitMQ can requeue any unacknowledged delivery.
        }
    }
}
