using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskProcessor;

// Ma nguon 6.5, 6.6: consumer trong BackgroundService, xu ly xong moi ack.
public sealed class QueueWorker(IConnection connection, IConfiguration config, ILogger<QueueWorker> logger)
    : BackgroundService
{
    private readonly string _name = config["Worker:Name"] ?? "W1";
    private readonly int _delaySeconds = config.GetValue("Worker:DelaySeconds", 2);
    private readonly ushort _prefetch = config.GetValue<ushort>("Worker:PrefetchCount", 1);
    private int _done;
    private int _nacks;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);   // (1)
        await channel.QueueDeclareAsync(QueueNames.TaskQueue, durable: true,
            exclusive: false, autoDelete: false, cancellationToken: stoppingToken);                       // (2)
        // Prefetch: moi worker cam toi da N viec chua ack.
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: _prefetch, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);                                          // (3)
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var json = Encoding.UTF8.GetString(ea.Body.Span);
            TaskMessage? task;
            try { task = JsonSerializer.Deserialize<TaskMessage>(json); }
            catch (JsonException) { task = null; }

            // 3. Hong: doc khong duoc -> bo, khong tra lai hang doi.
            if (task is null)
            {
                logger.LogWarning("[{W}] Thong diep hong, tu choi (nack, requeue=false): {Json}", _name, json);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
                _nacks++;
                return;
            }

            var again = ea.Redelivered ? " (GIAO LAI)" : "";
            // PI 6.2 cau 2: muc uu tien 3 lam 1 giay thay vi DelaySeconds.
            var delay = task.Priority >= 3 ? 1 : _delaySeconds;
            logger.LogInformation("[{W}] Nhan {Id} (uu tien {P}): {Name}{Again} -> dang xu ly {D}s...",
                _name, task.TaskId, task.Priority, task.TaskName, again, delay);
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(delay));
                // Gia lap loi tam thoi: lan giao dau cua viec "tam-thoi" that bai.
                if (task.TaskName.StartsWith("tam-thoi") && !ea.Redelivered)
                    throw new TimeoutException("loi tam thoi");

                // 1. Xong -> ack, broker xoa thong diep.
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                _done++;
                logger.LogInformation("[{W}] Xong {Id} -> ack. Tong da xu ly: {Done}", _name, task.TaskId, _done);
            }
            catch (Exception ex)
            {
                // 2. Loi tam -> nack requeue=true, viec quay lai hang doi cho worker khac.
                logger.LogWarning("[{W}] {Id} {Err} -> nack, requeue=true (tra lai hang doi)", _name, task.TaskId, ex.Message);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
                _nacks++;
            }
        };

        await channel.BasicConsumeAsync(QueueNames.TaskQueue, autoAck: false, consumer: consumer,
            cancellationToken: stoppingToken);                                                            // (4)
        logger.LogInformation("[{W}] Dang cho viec tren '{Q}' (prefetch {P})...", _name, QueueNames.TaskQueue, _prefetch);

        try { await Task.Delay(Timeout.Infinite, stoppingToken); }                                        // (5)
        catch (OperationCanceledException) { }
        // PI 6.2 cau 3: tong ket khi Host dung worker (Ctrl+C).
        logger.LogInformation("[{W}] Dung worker: {Done} viec xong, {Nack} lan nack", _name, _done, _nacks);
    }
}
