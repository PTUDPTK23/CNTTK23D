using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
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
    private readonly string _name = configuration["Worker:Name"] ?? "W1";
    private readonly int _delaySeconds = configuration.GetValue("Worker:DelaySeconds", 2);
    private readonly ushort _prefetchCount = configuration.GetValue<ushort>("Worker:PrefetchCount", 1);
    private int _done;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: QueueNames.TaskQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await channel.BasicQosAsync(0, _prefetchCount, false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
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
                task = null;
            }

            if (task is null ||
                string.IsNullOrWhiteSpace(task.TaskId) ||
                string.IsNullOrWhiteSpace(task.TaskName) ||
                task.Priority is < 1 or > 3)
            {
                logger.LogWarning("[{W}] Thong diep hong, tu choi (nack, requeue=false): {Json}", _name, json);
                await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false);
                return;
            }

            if (task.TaskName.Contains("tam-thoi", StringComparison.OrdinalIgnoreCase) && !ea.Redelivered)
            {
                logger.LogWarning("[{W}] {Id} loi tam thoi -> nack, requeue=true (tra lai hang doi)", _name, task.TaskId);
                await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: true);
                return;
            }

            var note = ea.Redelivered ? " (GIAO LAI)" : "";
            logger.LogInformation("[{W}] Nhan {Id}: {Name}{Note} -> dang xu ly {Sec}s...",
                _name, task.TaskId, task.TaskName, note, _delaySeconds);

            await Task.Delay(TimeSpan.FromSeconds(_delaySeconds), stoppingToken);

            var total = Interlocked.Increment(ref _done);
            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
            logger.LogInformation("[{W}] Xong {Id} -> ack. Tong da xu ly: {Total}", _name, task.TaskId, total);
        };

        await channel.BasicConsumeAsync(
            queue: QueueNames.TaskQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation("[{W}] Dang lang nghe '{Queue}'...", _name, QueueNames.TaskQueue);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("[{W}] Dung worker. Tong da xu ly: {Total}", _name, _done);
        }
    }
}