using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskProcessor;

public class QueueWorker(
    IConnection connection,
    IConfiguration configuration,
    ILogger<QueueWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var workerName = configuration["Worker:Name"] ?? "W1";
        var delaySeconds = configuration.GetValue<int>("Worker:DelaySeconds", 2);
        var processedCount = 0;
        var nackCount = 0;

        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken); // (1)
        await channel.QueueDeclareAsync(QueueNames.TaskQueue, durable: true,
            exclusive: false, autoDelete: false, cancellationToken: stoppingToken);                     // (2)

        var prefetchCount = configuration.GetValue<ushort>("Worker:PrefetchCount", 1);
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: prefetchCount, global: false,
            cancellationToken: stoppingToken);
        logger.LogInformation("[{Worker}] San sang nhan viec (prefetchCount={PrefetchCount}).", workerName, prefetchCount);

        async Task NackAsync(ulong deliveryTag, bool requeue)
        {
            await channel.BasicNackAsync(deliveryTag, multiple: false, requeue: requeue);
            Interlocked.Increment(ref nackCount);
        }

        var consumer = new AsyncEventingBasicConsumer(channel);                                         // (3)
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var json = Encoding.UTF8.GetString(ea.Body.Span);
            TaskMessage? task;
            try
            {
                task = JsonSerializer.Deserialize<TaskMessage>(json);
            }
            catch (JsonException)
            {
                // 3. Thong diep hong (JSON khong hop le) -> bo, khong requeue
                logger.LogWarning("[{Worker}] Thong diep hong, tu choi (nack, requeue=false): {Raw}", workerName, json);
                await NackAsync(ea.DeliveryTag, requeue: false);
                return;
            }

            if (task is null)
            {
                // 3. Thong diep rong/khong doc duoc -> bo, khong requeue
                logger.LogWarning("[{Worker}] Thong diep hong, tu choi (nack, requeue=false): {Raw}", workerName, json);
                await NackAsync(ea.DeliveryTag, requeue: false);
                return;
            }

            try
            {
                if (task.TaskName.Contains("tam-thoi", StringComparison.OrdinalIgnoreCase) && !ea.Redelivered)
                {
                    throw new InvalidOperationException("Loi tam thoi gia lap");
                }

                var effectiveDelaySeconds = task.Priority == 3 ? 1 : delaySeconds;
                var redeliveredNote = ea.Redelivered ? " (GIAO LAI)" : "";
                logger.LogInformation("[{Worker}] Nhan {TaskId} (uu tien {Priority}): {TaskName}{Redelivered} -> dang xu ly {Delay}s...",
                    workerName, task.TaskId, task.Priority, task.TaskName, redeliveredNote, effectiveDelaySeconds);
                await Task.Delay(TimeSpan.FromSeconds(effectiveDelaySeconds), stoppingToken);

                // 1. Xu ly xong -> ack, xoa khoi hang doi
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                var total = Interlocked.Increment(ref processedCount);
                logger.LogInformation("[{Worker}] Xong {TaskId} -> ack. Tong da xu ly: {Total}",
                    workerName, task.TaskId, total);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Worker dang dung -> tra lai hang doi de worker khac xu ly
                await NackAsync(ea.DeliveryTag, requeue: true);
            }
            catch (Exception)
            {
                // 2. Loi tam thoi khi xu ly -> nack + requeue de thu lai
                logger.LogWarning("[{Worker}] {TaskId} loi tam thoi -> nack, requeue=true (tra lai hang doi)",
                    workerName, task.TaskId);
                await NackAsync(ea.DeliveryTag, requeue: true);
            }
        };

        await channel.BasicConsumeAsync(QueueNames.TaskQueue,
            autoAck: false, consumer: consumer, cancellationToken: stoppingToken);                      // (4)
        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);                                        // (5)
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        finally
        {
            logger.LogInformation("[{Worker}] Dung worker. Tong so viec da lam: {Processed}, tong so lan nack: {Nack}.",
                workerName, Volatile.Read(ref processedCount), Volatile.Read(ref nackCount));
        }
    }
}
