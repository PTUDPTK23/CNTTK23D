using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskProcessor;

// Ben nhan: dang ky ham xu ly, RabbitMQ DAY thong diep toi (notify)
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
        var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);          // (1)
        await channel.QueueDeclareAsync(QueueNames.TaskQueue, durable: true,
            exclusive: false, autoDelete: false, cancellationToken: stoppingToken);                     // (2)

        // Prefetch: moi worker chi cam toi da N viec chua xong -> chia viec cong bang
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: _prefetch, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);                                        // (3)
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var json = Encoding.UTF8.GetString(ea.Body.Span);
            TaskMessage? task;
            try { task = JsonSerializer.Deserialize<TaskMessage>(json); }
            catch (JsonException) { task = null; }

            // Truong hop 3: hong -> tu choi, KHONG tra lai hang doi
            if (task is null)
            {
                _nacks++;
                logger.LogWarning("[{W}] Thong diep hong, tu choi (nack, requeue=false): {Json}", _name, json);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
                return;
            }

            var lai = ea.Redelivered ? " (GIAO LAI)" : "";
            var delay = task.Priority >= 3 ? 1 : _delaySeconds;   // luyen tap: uu tien 3 lam 1 giay
            logger.LogInformation("[{W}] Nhan {Id}: {Name} (uu tien {P}){Lai} -> dang xu ly {D}s...",
                _name, task.TaskId, task.TaskName, task.Priority, lai, delay);

            // Truong hop 2: loi tam (gia lap bang ten "tam-thoi", chi lan giao dau) -> tra lai hang doi
            if (task.TaskName.StartsWith("tam-thoi") && !ea.Redelivered)
            {
                _nacks++;
                logger.LogWarning("[{W}] {Id} loi tam thoi -> nack, requeue=true (tra lai hang doi)", _name, task.TaskId);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(delay));

            // Truong hop 1: xong -> ack, broker xoa thong diep
            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
            _done++;
            logger.LogInformation("[{W}] Xong {Id} -> ack. Tong da xu ly: {Done}", _name, task.TaskId, _done);
        };

        await channel.BasicConsumeAsync(QueueNames.TaskQueue, autoAck: false, consumer: consumer,
            cancellationToken: stoppingToken);                                                          // (4)
        logger.LogInformation("[{W}] Dang nghe '{Q}' (prefetch {P}). Ctrl+C de dung.", _name, QueueNames.TaskQueue, _prefetch);

        try { await Task.Delay(Timeout.Infinite, stoppingToken); }                                     // (5)
        catch (OperationCanceledException) { }

        logger.LogInformation("[{W}] Dung worker: {Done} viec xong, {Nack} lan nack", _name, _done, _nacks);
        await channel.CloseAsync();
    }
}
