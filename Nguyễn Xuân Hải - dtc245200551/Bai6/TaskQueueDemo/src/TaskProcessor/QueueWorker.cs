using System.Text.Json;
using Messaging.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskProcessor;

public sealed class QueueWorker(IConnection connection, IConfiguration config, ILogger<QueueWorker> logger) : BackgroundService
{
    private readonly string _name = config["Worker:Name"] ?? "W1";
    private readonly int _delaySeconds = Math.Max(1, config.GetValue("Worker:DelaySeconds", 2));
    private readonly ushort _prefetchCount = Math.Max((ushort)1, config.GetValue("Worker:PrefetchCount", (ushort)1));
    private readonly string _queue = config["Worker:QueueName"] ?? QueueNames.TaskQueue;
    private readonly bool _durable = config.GetValue("Worker:Durable", true);
    // Hai tuy chon chi dung de pha thu, mac dinh luon ack thu cong.
    private readonly bool _autoAck = config.GetValue("Worker:AutoAck", false);
    private readonly bool _skipAck = config.GetValue("Worker:SkipAck", false);
    private int _done, _nacks;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(_queue, durable: _durable, exclusive: false, autoDelete: false,
            arguments: null, cancellationToken: stoppingToken);
        await channel.BasicQosAsync(0, _prefetchCount, false, stoppingToken);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            TaskMessage? task;
            try
            {
                task = JsonSerializer.Deserialize<TaskMessage>(ea.Body.Span);
                if (task is null || string.IsNullOrWhiteSpace(task.TaskId) ||
                    string.IsNullOrWhiteSpace(task.TaskName) || task.Priority is < 1 or > 3)
                    throw new JsonException("Thong diep khong hop le.");
            }
            catch (JsonException)
            {
                logger.LogWarning("[{Worker}] Thong diep hong, tu choi (nack, requeue=false)", _name);
                if (!_autoAck)
                {
                    await channel.BasicNackAsync(ea.DeliveryTag, false, false);
                    Interlocked.Increment(ref _nacks);
                }
                return;
            }

            if (task.TaskName.StartsWith("tam-thoi", StringComparison.OrdinalIgnoreCase) && !ea.Redelivered)
            {
                logger.LogWarning("[{Worker}] {Id} loi tam thoi -> nack, requeue=true", _name, task.TaskId);
                if (!_autoAck)
                {
                    await channel.BasicNackAsync(ea.DeliveryTag, false, true);
                    Interlocked.Increment(ref _nacks);
                }
                return;
            }

            var delay = task.Priority == 3 ? 1 : _delaySeconds;
            logger.LogInformation("[{Worker}] Nhan {Id}: {Task} (uu tien {Priority}){Again} -> dang xu ly {Delay}s...",
                _name, task.TaskId, task.TaskName, task.Priority, ea.Redelivered ? " GIAO LAI" : "", delay);
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(delay), stoppingToken);
                stoppingToken.ThrowIfCancellationRequested();
                if (!_autoAck && !_skipAck)
                    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                var done = Interlocked.Increment(ref _done);
                logger.LogInformation("[{Worker}] Xong {Id} -> {Ack}. Tong da xu ly: {Done}", _name, task.TaskId,
                    _autoAck ? "autoAck" : _skipAck ? "SKIP ACK (pha thu)" : "ack", done);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Khong ack: broker se giao lai khi channel dong.
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "[{Worker}] Xu ly loi; tra lai hang doi", _name);
                if (!_autoAck && channel.IsOpen)
                {
                    await channel.BasicNackAsync(ea.DeliveryTag, false, true);
                    Interlocked.Increment(ref _nacks);
                }
            }
        };
        await channel.BasicConsumeAsync(_queue, autoAck: _autoAck, consumer: consumer, cancellationToken: stoppingToken);
        logger.LogInformation("[{Worker}] Lang nghe {Queue} (prefetch={Prefetch})", _name, _queue, _prefetchCount);
        try { await Task.Delay(Timeout.Infinite, stoppingToken); }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        finally
        {
            logger.LogInformation("[{Worker}] Dung worker: {Done} viec xong, {Nack} lan nack", _name, _done, _nacks);
        }
    }
}
