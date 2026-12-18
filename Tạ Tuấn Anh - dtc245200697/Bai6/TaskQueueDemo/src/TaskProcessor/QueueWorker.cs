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
                logger.LogWarning("[{Worker}] Thong diep rong/khong hop le; ack/nack se duoc them o buoc 7.", workerName);
                return;
            }

            logger.LogInformation(
                "[{Worker}] Nhan {TaskId}: {TaskName} -> dang xu ly {Delay}s...",
                workerName,
                task.TaskId,
                task.TaskName,
                delaySeconds);
            await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);
            logger.LogInformation(
                "[{Worker}] Xu ly xong {TaskId}; thong diep chua ack (buoc 7).",
                workerName,
                task.TaskId);
        };

        await channel.BasicConsumeAsync(
            queue: QueueNames.TaskQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation("[{Worker}] Dang lang nghe hang doi {Queue}.", workerName, QueueNames.TaskQueue);
        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
    }
}
