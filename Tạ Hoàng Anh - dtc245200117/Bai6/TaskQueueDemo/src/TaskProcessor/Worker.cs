using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskProcessor;

public class QueueWorker(
    ILogger<QueueWorker> logger,
    IConnection connection,
    IConfiguration configuration) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var workerName = configuration["Worker:Name"];
        if (string.IsNullOrWhiteSpace(workerName))
        {
            workerName = "W1";
        }

        var prefetchCount = configuration.GetValue<ushort>("Worker:PrefetchCount", 1);

        logger.LogInformation(
            "[{WorkerName}] Connected to RabbitMQ (IsOpen: {IsOpen}, PrefetchCount: {PrefetchCount})",
            workerName, connection.IsOpen, prefetchCount);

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

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var rawBody = Encoding.UTF8.GetString(ea.Body.Span);
            TaskMessage? task;

            try
            {
                task = JsonSerializer.Deserialize<TaskMessage>(rawBody);
            }
            catch (JsonException ex)
            {
                logger.LogWarning(
                    ex,
                    "[{WorkerName}] Invalid JSON (Redelivered={Redelivered}), nack requeue=false.",
                    workerName, ea.Redelivered);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                return;
            }

            if (task is null || string.IsNullOrWhiteSpace(task.TaskId) || string.IsNullOrWhiteSpace(task.TaskName))
            {
                logger.LogWarning(
                    "[{WorkerName}] Invalid TaskMessage payload (Redelivered={Redelivered}), nack requeue=false.",
                    workerName, ea.Redelivered);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                return;
            }

            if (task.TaskName.StartsWith("tam-thoi", StringComparison.Ordinal) && !ea.Redelivered)
            {
                logger.LogWarning(
                    "[{WorkerName}] Transient failure for {TaskId} ({TaskName}), Redelivered={Redelivered}. Nack requeue=true.",
                    workerName, task.TaskId, task.TaskName, ea.Redelivered);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true, cancellationToken: stoppingToken);
                return;
            }

            logger.LogInformation(
                "[{WorkerName}] Processing {TaskId} ({TaskName}), Redelivered={Redelivered}...",
                workerName, task.TaskId, task.TaskName, ea.Redelivered);

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);

            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
            logger.LogInformation(
                "[{WorkerName}] Acked {TaskId} ({TaskName}), Redelivered={Redelivered}.",
                workerName, task.TaskId, task.TaskName, ea.Redelivered);
        };

        await channel.BasicConsumeAsync(
            queue: QueueNames.TaskQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
        }
    }
}
