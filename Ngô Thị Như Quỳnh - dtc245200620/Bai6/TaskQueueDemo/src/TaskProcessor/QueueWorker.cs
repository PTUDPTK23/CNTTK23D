using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskProcessor;

public sealed class QueueWorker(IConnection connection, IConfiguration configuration,
    ILogger<QueueWorker> logger) : BackgroundService
{
    private readonly string _name = configuration["Worker:Name"] ?? "W1";
    private readonly int _delaySeconds = configuration.GetValue("Worker:DelaySeconds", 2);
    private readonly ushort _prefetch = configuration.GetValue<ushort>("Worker:PrefetchCount", 1);
    private int _done;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(QueueNames.TaskQueue, durable: true, exclusive: false,
            autoDelete: false, arguments: null, cancellationToken: stoppingToken);
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: _prefetch,
            global: false, cancellationToken: stoppingToken);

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

            if (task is null || string.IsNullOrWhiteSpace(task.TaskId) ||
                string.IsNullOrWhiteSpace(task.TaskName))
            {
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
                logger.LogWarning("[{W}] Thông điệp hỏng -> nack, requeue=false: {Json}", _name, json);
                return;
            }

            // Chỉ giả lập lỗi ở lần nhận đầu để thông điệp không quay vòng mãi.
            if (task.TaskName.StartsWith("tam-thoi ", StringComparison.OrdinalIgnoreCase) && !ea.Redelivered)
            {
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
                logger.LogWarning("[{W}] {Id} lỗi tạm thời -> nack, requeue=true", _name, task.TaskId);
                return;
            }

            logger.LogInformation("[{W}] Nhận {Id}: {Name}{Retry} -> đang xử lý {Delay}s",
                _name, task.TaskId, task.TaskName, ea.Redelivered ? " (GIAO LẠI)" : "", _delaySeconds);
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(_delaySeconds), stoppingToken);
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                logger.LogInformation("[{W}] Xong {Id} -> ack. Tổng đã xử lý: {Done}",
                    _name, task.TaskId, ++_done);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Khi đóng kênh, RabbitMQ sẽ giao lại việc chưa được ack.
            }
        };

        await channel.BasicConsumeAsync(QueueNames.TaskQueue, autoAck: false,
            consumer: consumer, cancellationToken: stoppingToken);
        logger.LogInformation("[{W}] Đang chờ tại {Queue}, prefetch = {Count}",
            _name, QueueNames.TaskQueue, _prefetch);
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}