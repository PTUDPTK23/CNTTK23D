using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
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
        var delaySeconds = Math.Max(0, configuration.GetValue("Worker:DelaySeconds", 2));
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

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            TaskMessage? task;
            try
            {
                var json = Encoding.UTF8.GetString(ea.Body.Span);
                task = JsonSerializer.Deserialize<TaskMessage>(json);
            }
            catch (JsonException exception)
            {
                logger.LogWarning(
                    "[{Worker}] JSON hong ({Reason}); nack requeue=false.",
                    workerName,
                    exception.Message);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                return;
            }

            if (task is null)
            {
                logger.LogWarning("[{Worker}] Thong diep rong; nack requeue=false.", workerName);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                return;
            }

            logger.LogInformation(
                "[{Worker}] Nhan {TaskId}: {TaskName}{Redelivery}",
                workerName,
                task.TaskId,
                task.TaskName,
                ea.Redelivered ? " (GIAO LAI)" : string.Empty);

            if (task.TaskName.Contains("tam-thoi", StringComparison.OrdinalIgnoreCase) && !ea.Redelivered)
            {
                logger.LogWarning("[{Worker}] {TaskId} loi tam thoi -> nack, requeue=true.", workerName, task.TaskId);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true, cancellationToken: stoppingToken);
                return;
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);
                logger.LogInformation("[{Worker}] Xong {TaskId} -> ack.", workerName, task.TaskId);
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "[{Worker}] {TaskId} loi xu ly -> nack, requeue=true.", workerName, task.TaskId);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true, cancellationToken: stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(
            queue: QueueNames.TaskQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation("[{Worker}] Dang lang nghe hang doi {Queue}; prefetch={Prefetch}.", workerName, QueueNames.TaskQueue, prefetchCount);
        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
    }
}
