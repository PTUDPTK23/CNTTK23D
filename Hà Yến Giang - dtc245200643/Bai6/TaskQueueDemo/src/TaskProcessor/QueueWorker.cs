
using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskProcessor;

public class QueueWorker(
    IConnection connection,
    ILogger<QueueWorker> logger,
    IConfiguration configuration) : BackgroundService
{
    private readonly string workerName =
        configuration["Worker:Name"] ?? "W1";

    private readonly int delaySeconds =
        Math.Max(0, configuration.GetValue<int>(
            "Worker:DelaySeconds", 2));

    private readonly ushort prefetchCount =
        Math.Max((ushort)1, configuration.GetValue<ushort>(
            "Worker:PrefetchCount", 1));

    private static int totalProcessed = 0;

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: stoppingToken);

        // Giới hạn số thông điệp chưa ACK mà Worker nhận.
        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: prefetchCount,
            global: false,
            cancellationToken: stoppingToken);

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
            try
            {
                var json = Encoding.UTF8.GetString(ea.Body.Span);

                TaskMessage? task;

                try
                {
                    task = JsonSerializer.Deserialize<TaskMessage>(json);
                }
                catch (JsonException)
                {
                    logger.LogError(
                        "[{Worker}] Thong diep hong, tu choi: {Json}",
                        workerName, json);

                    await channel.BasicNackAsync(
                        ea.DeliveryTag,
                        multiple: false,
                        requeue: false);

                    return;
                }

                if (task is null)
                {
                    logger.LogError(
                        "[{Worker}] Thong diep khong hop le!",
                        workerName);

                    await channel.BasicNackAsync(
                        ea.DeliveryTag,
                        multiple: false,
                        requeue: false);

                    return;
                }

                // Mô phỏng lỗi tạm thời ở lần nhận đầu tiên.
                // Redelivered giúp nhận biết thông điệp đã được gửi lại,
                // kể cả khi thông điệp chuyển từ W1 sang W2.
                if (task.TaskName.Contains(
                    "tam-thoi",
                    StringComparison.OrdinalIgnoreCase)
                    && !ea.Redelivered)
                {
                    logger.LogWarning(
                        "[{Worker}] {TaskId} loi tam thoi -> nack, requeue=true",
                        workerName, task.TaskId);

                    await channel.BasicNackAsync(
                        ea.DeliveryTag,
                        multiple: false,
                        requeue: true);

                    return;
                }

                logger.LogInformation(
                    "[{Worker}] Nhan {TaskId}: {TaskName} -> dang xu ly {Delay}s...",
                    workerName,
                    task.TaskId,
                    task.TaskName,
                    delaySeconds);

                await Task.Delay(
                    TimeSpan.FromSeconds(delaySeconds),
                    stoppingToken);

                await channel.BasicAckAsync(
                    ea.DeliveryTag,
                    multiple: false);

                int completed = Interlocked.Increment(
                    ref totalProcessed);

                logger.LogInformation(
                    "[{Worker}] Xong {TaskId} -> ack. Tong da xu ly: {Total}",
                    workerName, task.TaskId, completed);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "[{Worker}] Loi khi xu ly thong diep!",
                    workerName);

                if (channel.IsOpen)
                {
                    await channel.BasicNackAsync(
                        ea.DeliveryTag,
                        multiple: false,
                        requeue: true);
                }
            }
        };

        await channel.BasicConsumeAsync(
            queue: QueueNames.TaskQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation(
            "[{Worker}] Dang cho thong diep tu RabbitMQ... PrefetchCount={Prefetch}, DelaySeconds={Delay}",
            workerName, prefetchCount, delaySeconds);

        // Khi Host dừng, stoppingToken được kích hoạt.
        // ExecuteAsync kết thúc và await using đóng Channel.
        await Task.Delay(
            Timeout.Infinite,
            stoppingToken);
    }
}
