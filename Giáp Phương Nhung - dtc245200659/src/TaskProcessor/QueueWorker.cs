using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskProcessor;

public class QueueWorker : BackgroundService
{
    private const string QueueName = "demo.task.queue";
    private readonly IConnection _connection;
    private readonly ILogger<QueueWorker> _logger;
    private readonly string _workerName;
    private readonly int _delaySeconds;
    private readonly ushort _prefetchCount;

    public QueueWorker(IConnection connection, IConfiguration configuration, ILogger<QueueWorker> logger)
    {
        _connection = connection;
        _logger = logger;
        _workerName = configuration["Worker:Name"] ?? "W1";
        _delaySeconds = configuration.GetValue("Worker:DelaySeconds", 2);
        _prefetchCount = (ushort)configuration.GetValue("Worker:PrefetchCount", 1);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Channel: mỗi worker một kênh, tự đóng gọn khi stoppingToken hủy
        await using var channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: _prefetchCount, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var tag = ea.DeliveryTag;
            TaskMessage? task;

            try
            {
                var json = Encoding.UTF8.GetString(ea.Body.Span);
                task = JsonSerializer.Deserialize<TaskMessage>(json);
                if (task is null)
                {
                    _logger.LogWarning("[{Worker}] JSON rong/khong hop le -> BasicNack(requeue: false) [Tag={Tag}]", _workerName, tag);
                    await channel.BasicNackAsync(tag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                    return;
                }
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "[{Worker}] Loi parse JSON -> BasicNack(requeue: false) [Tag={Tag}]", _workerName, tag);
                await channel.BasicNackAsync(tag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                return;
            }

            try
            {
                _logger.LogInformation("[{Worker}] Nhan {TaskId}: {TaskName} -> dang xu ly {Delay}s...", _workerName, task.TaskId, task.TaskName, _delaySeconds);
                await Task.Delay(TimeSpan.FromSeconds(_delaySeconds), stoppingToken);

                await channel.BasicAckAsync(tag, multiple: false, cancellationToken: stoppingToken);
                _logger.LogInformation("[{Worker}] Xong {TaskId} -> ack", _workerName, task.TaskId);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "[{Worker}] Loi tam khi xu ly {TaskId} -> BasicNack(requeue: true) [Tag={Tag}]", _workerName, task.TaskId, tag);
                await channel.BasicNackAsync(tag, multiple: false, requeue: true, cancellationToken: stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation("[{Worker}] Dang lang nghe hang doi '{Queue}' (Delay={Delay}s, Prefetch={Prefetch})...", _workerName, QueueName, _delaySeconds, _prefetchCount);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("[{Worker}] Nhan lenh dung, dang dong kenh gon gang...", _workerName);
        }
    }
}
