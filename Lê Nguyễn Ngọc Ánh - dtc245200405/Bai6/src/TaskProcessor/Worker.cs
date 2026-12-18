using RabbitMQ.Client.Events;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

namespace TaskProcessor;

public sealed class QueueWorker(
    IConnection connection,
    IConfiguration configuration,
    ILogger<QueueWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var workerName = configuration["Worker:Name"] ?? "W1";
        var delaySeconds = configuration.GetValue<int>("Worker:DelaySeconds", 2);
        var prefetchCount = configuration.GetValue<ushort>("Worker:PrefetchCount", 1);

        await using var channel = await connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(
            queue: QueueNames.TaskQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: prefetchCount,
            global: false);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            var message = JsonSerializer.Deserialize<TaskMessage>(eventArgs.Body.Span);

            if (message is null)
            {
                logger.LogWarning(
                    "[{WorkerName}] Bo qua tin nhan rong, delivery tag {DeliveryTag}",
                    workerName, eventArgs.DeliveryTag);
                await channel.BasicNackAsync(
                    deliveryTag: eventArgs.DeliveryTag,
                    multiple: false,
                    requeue: false);
                return;
            }

            logger.LogInformation(
                "[{WorkerName}] Nhan cong viec {TaskId}: {TaskName} (uu tien {Priority})",
                workerName, message.TaskId, message.TaskName, message.Priority);

            await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);

            logger.LogInformation("[{WorkerName}] Xu ly xong {TaskId}", workerName, message.TaskId);
            await channel.BasicAckAsync(
                deliveryTag: eventArgs.DeliveryTag,
                multiple: false);
        };

        await channel.BasicConsumeAsync(
            queue: QueueNames.TaskQueue,
            autoAck: false,
            consumer: consumer);

        logger.LogInformation(
            "Worker {WorkerName} dang lang nghe queue {QueueName} (prefetch {PrefetchCount})",
            workerName, QueueNames.TaskQueue, prefetchCount);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}