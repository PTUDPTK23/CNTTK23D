using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskProcessor;

public sealed class QueueWorker(IConnection connection, IConfiguration configuration, ILogger<QueueWorker> logger) : BackgroundService
{
    private int _done = 0, _nacks = 0;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var name = configuration["Worker:Name"] ?? "W1";
        var delaySeconds = configuration.GetValue("Worker:DelaySeconds", 2);
        var prefetch = configuration.GetValue<ushort>("Worker:PrefetchCount", 1);
        if (string.IsNullOrWhiteSpace(name) || delaySeconds < 0 || prefetch == 0)
            throw new InvalidOperationException("Worker: Name khong rong, DelaySeconds >= 0, PrefetchCount >= 1.");

        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        try
        {
            await channel.QueueDeclareAsync(QueueNames.TaskQueue, durable: true, exclusive: false,
                autoDelete: false, arguments: null, cancellationToken: stoppingToken);
            await channel.BasicQosAsync(0, prefetch, global: false, cancellationToken: stoppingToken);
            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += async (_, ea) =>
            {
                TaskMessage? task;
                try
                {
                    task = JsonSerializer.Deserialize<TaskMessage>(ea.Body.Span);
                    if (task is null || string.IsNullOrWhiteSpace(task.TaskId) || string.IsNullOrWhiteSpace(task.TaskName) ||
                        task.Priority is < 1 or > 3 || task.CreatedAt == default)
                        throw new JsonException("Thieu hoac sai truong hop dong.");
                }
                catch (JsonException ex)
                {
                    await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                    _nacks++;
                    logger.LogWarning("[{W}] Thong diep hong -> nack, requeue=false: {Error}", name, ex.Message);
                    return;
                }
                if (task.TaskName.StartsWith("tam-thoi", StringComparison.OrdinalIgnoreCase) && !ea.Redelivered)
                {
                    await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true, cancellationToken: stoppingToken);
                    _nacks++;
                    logger.LogWarning("[{W}] {Id}: {Task} (uu tien {P}) loi tam thoi -> nack, requeue=true",
                        name, task.TaskId, task.TaskName, task.Priority);
                    return;
                }
                var delay = task.Priority == 3 ? 1 : delaySeconds;
                logger.LogInformation("[{W}] Nhan {Id}: {Task} (uu tien {P}) {Redelivery}-> dang xu ly {Delay}s...",
                    name, task.TaskId, task.TaskName, task.Priority, ea.Redelivered ? "(GIAO LAI) " : "", delay);
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(delay), stoppingToken);
                    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                    _done++;
                    logger.LogInformation("[{W}] Xong {Id} -> ack. Tong da xu ly: {Done}", name, task.TaskId, _done);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            };
            await channel.BasicConsumeAsync(QueueNames.TaskQueue, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
            logger.LogInformation("[{W}] San sang. Prefetch={Prefetch}", name, prefetch);
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        finally
        {
            // Dong kenh tra viec chua ack ve broker, khong ack khi dang dung.
            await channel.CloseAsync();
            logger.LogInformation("[{W}] Dung worker: {Done} viec xong, {Nack} lan nack", name, _done, _nacks);
        }
    }
}
