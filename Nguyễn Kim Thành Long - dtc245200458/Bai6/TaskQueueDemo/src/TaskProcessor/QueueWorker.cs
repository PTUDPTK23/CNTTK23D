using System.Text;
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
        var delaySeconds = configuration.GetValue("Worker:DelaySeconds", 2);
        var prefetchCount = configuration.GetValue("Worker:PrefetchCount", 1);

        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: QueueNames.TaskQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var json = Encoding.UTF8.GetString(ea.Body.Span);
            var task = JsonSerializer.Deserialize<TaskMessage>(json);

            if (task is null)
            {
                logger.LogWarning("[{Name}] Nhan thong diep rong hoac khong hop le: {Json}", workerName, json);
                return;
            }

            logger.LogInformation(
                "[{Name}] Nhan {TaskId}: {TaskName} (uu tien {Priority}) [DeliveryTag={DeliveryTag}]",
                workerName,
                task.TaskId,
                task.TaskName,
                task.Priority,
                ea.DeliveryTag);

            await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);

            // Tam thoi ack o Buoc 6; Buoc 7 se bo sung BasicQosAsync (prefetchCount={Prefetch}) va du 3 nhanh ack/nack.
            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
        };

        await channel.BasicConsumeAsync(
            queue: QueueNames.TaskQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation(
            "[{Name}] Dang lang nghe hang doi '{Queue}' (autoAck=false, delay={Delay}s, prefetch={Prefetch})...",
            workerName,
            QueueNames.TaskQueue,
            delaySeconds,
            prefetchCount);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("[{Name}] Dang dung worker va dong channel...", workerName);
        }
    }
}
