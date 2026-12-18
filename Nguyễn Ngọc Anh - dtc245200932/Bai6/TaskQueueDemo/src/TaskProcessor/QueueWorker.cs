using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskProcessor;

public sealed class QueueWorker(IConnection connection, IConfiguration config, ILogger<QueueWorker> logger) : BackgroundService
{
    private int _processedCount = 0;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var workerName = config["Worker:Name"] ?? "W1";
        var prefetchCount = ushort.TryParse(config["Worker:PrefetchCount"], out var p) ? p : (ushort)1;

        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: QueueNames.TaskQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: prefetchCount, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var tag = ea.DeliveryTag;
            var rawText = Encoding.UTF8.GetString(ea.Body.Span);
            TaskMessage? task = null;

            try
            {
                task = JsonSerializer.Deserialize<TaskMessage>(rawText);
            }
            catch
            {
                Console.WriteLine($"[{workerName}] Thong diep hong, tu choi (nack, requeue=false): {rawText}");
                await channel.BasicNackAsync(deliveryTag: tag, multiple: false, requeue: false);
                return;
            }

            if (task is null)
            {
                await channel.BasicNackAsync(deliveryTag: tag, multiple: false, requeue: false);
                return;
            }

            if (task.TaskName.StartsWith("tam-thoi") && !ea.Redelivered)
            {
                Console.WriteLine($"[{workerName}] {task.TaskId} loi tam thoi -> nack, requeue=true (tra lai hang doi)");
                await channel.BasicNackAsync(deliveryTag: tag, multiple: false, requeue: true);
                return;
            }

            var redeliveredTag = ea.Redelivered ? " (GIAO LAI)" : "";
            Console.WriteLine($"[{workerName}] Nhan {task.TaskId}: {task.TaskName}{redeliveredTag} -> dang xu ly 2s...");
            await Task.Delay(2000, stoppingToken);

            await channel.BasicAckAsync(deliveryTag: tag, multiple: false);
            var total = Interlocked.Increment(ref _processedCount);
            Console.WriteLine($"[{workerName}] Xong {task.TaskId} -> ack. Tong da xu ly: {total}");
        };

        await channel.BasicConsumeAsync(
            queue: QueueNames.TaskQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        Console.WriteLine($"[{workerName}] San sang lang nghe '{QueueNames.TaskQueue}' (PrefetchCount={prefetchCount})...");
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
