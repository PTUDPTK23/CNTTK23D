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
    private int _done;
    private int _nacks;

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

        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: (ushort)prefetchCount,
            global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var json = Encoding.UTF8.GetString(ea.Body.Span);
            TaskMessage? task = null;

            try
            {
                task = JsonSerializer.Deserialize<TaskMessage>(json);
            }
            catch (JsonException)
            {
                // Xu ly o nhanh thong diep hong ben duoi
            }

            if (task is null)
            {
                logger.LogWarning("[{Name}] Thong diep hong, tu choi (nack, requeue=false): {Json}", workerName, json);
                Interlocked.Increment(ref _nacks);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
                return;
            }

            if (task.TaskName.Contains("tam-thoi", StringComparison.OrdinalIgnoreCase) && !ea.Redelivered)
            {
                logger.LogWarning(
                    "[{Name}] {TaskId} loi tam thoi -> nack, requeue=true (tra lai hang doi)",
                    workerName,
                    task.TaskId);
                Interlocked.Increment(ref _nacks);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
                return;
            }

            var redeliveredFlag = ea.Redelivered ? " (GIAO LAI)" : string.Empty;
            logger.LogInformation(
                "[{Name}] Nhan {TaskId}: {TaskName} (uu tien {Priority}){Redelivered} -> dang xu ly {Delay}s...",
                workerName,
                task.TaskId,
                task.TaskName,
                task.Priority,
                redeliveredFlag,
                delaySeconds);

            await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);
            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);

            var done = Interlocked.Increment(ref _done);
            logger.LogInformation("[{Name}] Xong {TaskId} -> ack. Tong da xu ly: {Done}", workerName, task.TaskId, done);
        };

        await channel.BasicConsumeAsync(
            queue: QueueNames.TaskQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation(
            "[{Name}] San sang nhan viec tu '{Queue}' (prefetch={Prefetch}, delay={Delay}s)...",
            workerName,
            QueueNames.TaskQueue,
            prefetchCount,
            delaySeconds);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation(
                "[{Name}] Dang dung worker. Tong da xu ly: {Done}, tong nack: {Nacks}.",
                workerName,
                _done,
                _nacks);
        }
    }
}
