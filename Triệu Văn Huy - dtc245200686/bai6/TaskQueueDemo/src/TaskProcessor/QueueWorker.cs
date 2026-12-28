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

        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: _prefetchCount,
            global: false,
            cancellationToken: stoppingToken);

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

            // Trường hợp 3: JSON hỏng -> nack, requeue: false (bỏ)
            if (task is null)
            {
                logger.LogWarning("[{W}] Thong diep hong, tu choi (nack, requeue=false): {Json}", _name, json);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                return;
            }

            // Trường hợp 2: Lỗi tạm thời (lần đầu gặp chữ "tam-thoi") -> nack, requeue: true (trả lại hàng đợi)
            if (!ea.Redelivered && task.TaskName.Contains("tam-thoi", StringComparison.OrdinalIgnoreCase))
            {
                logger.LogWarning("[{W}] {Id} loi tam thoi -> nack, requeue=true (tra lai hang doi)", _name, task.TaskId);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true, cancellationToken: stoppingToken);
                return;
            }

            // Trường hợp 1: Xử lý bình thường -> ack (xong, xóa)
            var redeliveredNote = ea.Redelivered ? " (GIAO LAI)" : string.Empty;
            logger.LogInformation("[{W}] Nhan {Id}: {Name}{Note} -> dang xu ly {Delay}s...",
                _name, task.TaskId, task.TaskName, redeliveredNote, _delaySeconds);

            await Task.Delay(TimeSpan.FromSeconds(_delaySeconds), stoppingToken);

            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
            var total = Interlocked.Increment(ref _done);
            logger.LogInformation("[{W}] Xong {Id} -> ack. Tong da xu ly: {Total}", _name, task.TaskId, total);
        };

        await channel.BasicConsumeAsync(
            queue: QueueNames.TaskQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation("[{W}] Dang lang nghe hang doi '{Queue}' (prefetch={Prefetch})...",
            _name, QueueNames.TaskQueue, _prefetchCount);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}