using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text.Json;

namespace TaskProcessor;

public class Worker(ILogger<Worker> logger, IConfiguration configuration) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var name = configuration["Worker:Name"] ?? "Worker-1";
        var factory = new ConnectionFactory { HostName = configuration["RabbitMq:HostName"] ?? "localhost" };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(QueueNames.TaskQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);
        var total = 0;
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            TaskMessage? task;
            try
            {
                task = JsonSerializer.Deserialize<TaskMessage>(delivery.Body.Span);
                if (task is null || string.IsNullOrWhiteSpace(task.TaskName))
                    throw new JsonException("Missing task");
            }
            catch (JsonException)
            {
                logger.LogWarning("[{Name}] JSON hong - NACK khong requeue", name);
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
                return;
            }
            logger.LogInformation("[{Name}] Nhan {Id}: {Task}, priority={Priority} {Redelivery}", name,
                task.TaskId, task.TaskName, task.Priority, delivery.Redelivered ? "GIAO LAI" : "");
            if (task.TaskName.Contains("tam-thoi") && !delivery.Redelivered)
            {
                logger.LogWarning("[{Name}] Loi tam thoi - NACK requeue", name);
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true);
                return;
            }
            await Task.Delay(TimeSpan.FromSeconds(task.Priority == 3 ? 1 : 2), stoppingToken);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
            logger.LogInformation("[{Name}] ACK {Id}; tong hoan thanh {Total}", name, task.TaskId, ++total);
        };
        await channel.BasicConsumeAsync(QueueNames.TaskQueue, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
        logger.LogInformation("[{Name}] Dang cho viec tu {Queue} (durable=true, autoAck=false, prefetchCount=1)", name, QueueNames.TaskQueue);
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
