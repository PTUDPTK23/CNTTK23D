using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskProcessor;

public sealed class QueueWorker(IConnection connection, IConfiguration configuration, ILogger<QueueWorker> logger)
    : BackgroundService
{
    private readonly string _name = configuration["Worker:Name"] ?? "W1";
    private readonly int _delaySeconds = configuration.GetValue("Worker:DelaySeconds", 2);
    private readonly ushort _prefetch = configuration.GetValue<ushort>("Worker:PrefetchCount", 1);
    private int _done;
    private int _nacks;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(QueueNames.TaskQueue, durable: true,
            exclusive: false, autoDelete: false, cancellationToken: stoppingToken);

        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: _prefetch, global: false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var json = Encoding.UTF8.GetString(ea.Body.Span);

            TaskMessage? task = null;
            try { task = JsonSerializer.Deserialize<TaskMessage>(json); }
            catch (JsonException) { }

            if (task is null)
            {
                _nacks++;
                logger.LogWarning("[{W}] Thong diep hong, tu choi (nack, requeue=false): {Json}", _name, json);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
                return;
            }

            var giaoLai = ea.Redelivered ? " (GIAO LAI)" : "";
            var delay = task.Priority >= 3 ? 1 : _delaySeconds;
            logger.LogInformation("[{W}] Nhan {Id}: {Name} (uu tien {P}){R} -> dang xu ly {S}s...",
                _name, task.TaskId, task.TaskName, task.Priority, giaoLai, delay);

            if (task.TaskName.StartsWith("tam-thoi") && !ea.Redelivered)
            {
                _nacks++;
                logger.LogWarning("[{W}] {Id} loi tam thoi -> nack, requeue=true (tra lai hang doi)", _name, task.TaskId);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(delay));
            _done++;
            logger.LogInformation("[{W}] Xong {Id} -> ack. Tong da xu ly: {Done}", _name, task.TaskId, _done);
            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
        };

        await channel.BasicConsumeAsync(QueueNames.TaskQueue, autoAck: false, consumer: consumer,
            cancellationToken: stoppingToken);
        logger.LogInformation("[{W}] Dang lang nghe '{Q}' (prefetch={P}, xu ly {S}s/viec). Ctrl+C de dung.",
            _name, QueueNames.TaskQueue, _prefetch, _delaySeconds);

        try { await Task.Delay(Timeout.Infinite, stoppingToken); }
        catch (OperationCanceledException) { }

        logger.LogInformation("[{W}] Dung worker: {Done} viec xong, {Nack} lan nack", _name, _done, _nacks);
        await channel.CloseAsync();
    }
}