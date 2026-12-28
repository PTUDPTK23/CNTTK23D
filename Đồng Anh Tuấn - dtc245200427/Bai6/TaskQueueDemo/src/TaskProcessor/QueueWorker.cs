using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskProcessor;

public sealed class QueueWorker(IConnection connection, IConfiguration config, ILogger<QueueWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var name = config.GetValue("Worker:Name", "W1")!;
        var delay = TimeSpan.FromSeconds(config.GetValue("Worker:DelaySeconds", 2));
        var prefetch = config.GetValue<ushort>("Worker:PrefetchCount", 1);
        var completed = 0;

        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(QueueNames.TaskQueue, durable: true, exclusive: false,
            autoDelete: false, cancellationToken: stoppingToken);
        await channel.BasicQosAsync(0, prefetch, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            TaskMessage? message;
            try
            {
                message = JsonSerializer.Deserialize<TaskMessage>(delivery.Body.Span);
            }
            catch (JsonException)
            {
                message = null;
            }

            if (message is null || string.IsNullOrWhiteSpace(message.TaskId) || string.IsNullOrWhiteSpace(message.TaskName))
            {
                var payload = Encoding.UTF8.GetString(delivery.Body.Span);
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, stoppingToken);
                logger.LogWarning("[{Worker}] Thong diep hong, tu choi (nack, requeue=false): {Payload}", name, payload);
                return;
            }

            if (message.TaskName.StartsWith("tam-thoi ", StringComparison.OrdinalIgnoreCase) && !delivery.Redelivered)
            {
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true, stoppingToken);
                logger.LogWarning("[{Worker}] {TaskId} loi tam thoi -> nack, requeue=true", name, message.TaskId);
                return;
            }

            logger.LogInformation("[{Worker}] Nhan {TaskId}: {TaskName}{Redelivery} -> dang xu ly {Seconds}s...",
                name, message.TaskId, message.TaskName, delivery.Redelivered ? " (GIAO LAI)" : "", delay.TotalSeconds);
            await Task.Delay(delay, stoppingToken);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, stoppingToken);
            logger.LogInformation("[{Worker}] Xong {TaskId} -> ack. Tong da xu ly: {Total}", name, message.TaskId, ++completed);
        };

        await channel.BasicConsumeAsync(QueueNames.TaskQueue, autoAck: false, consumer: consumer,
            cancellationToken: stoppingToken);
        logger.LogInformation("[{Worker}] Dang doi viec (prefetch={Prefetch}).", name, prefetch);

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("[{Worker}] Dang dong kenh.", name);
        }
    }
}
