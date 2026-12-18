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
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken); // (1)
        await channel.QueueDeclareAsync(QueueNames.TaskQueue, durable: true,
            exclusive: false, autoDelete: false, cancellationToken: stoppingToken);                      // (2)

        var workerName = configuration["Worker:Name"] ?? "W1";
        var delaySeconds = configuration.GetValue<int>("Worker:DelaySeconds", 2);
        var prefetchCount = configuration.GetValue<ushort>("Worker:PrefetchCount", 1);
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: prefetchCount, global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);                                          // (3)
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var json = Encoding.UTF8.GetString(ea.Body.Span);
            TaskMessage? task;

            try
            {
                task = JsonSerializer.Deserialize<TaskMessage>(json);
            }
            catch (JsonException ex)
            {
                logger.LogWarning(ex, "[{WorkerName}] Thong diep JSON hong, tu choi (khong requeue).", workerName);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false); // 3 hong
                return;
            }

            if (task is null)
            {
                logger.LogWarning("[{WorkerName}] Thong diep rong (null), tu choi (khong requeue).", workerName);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false); // 3 hong
                return;
            }

            try
            {
                logger.LogInformation("[{WorkerName}] Dang xu ly {TaskId}: {TaskName} ({DelaySeconds}s)...",
                    workerName, task.TaskId, task.TaskName, delaySeconds);
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);

                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);                  // 1 xong
                logger.LogInformation("[{WorkerName}] Da xong va ACK {TaskId}", workerName, task.TaskId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "[{WorkerName}] Loi tam khi xu ly {TaskId}, dua lai vao hang doi.",
                    workerName, task.TaskId);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);  // 2 tam
            }
        };

        await channel.BasicConsumeAsync(QueueNames.TaskQueue,
            autoAck: false, consumer: consumer, cancellationToken: stoppingToken);                       // (4)
        await Task.Delay(Timeout.Infinite, stoppingToken);                                               // (5)
    }
}
