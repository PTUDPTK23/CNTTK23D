using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;

namespace TaskProcessor;

public sealed class QueueWorker : BackgroundService
{
    private readonly IConnection _connection;
    private readonly ILogger<QueueWorker> _logger;

    private readonly string _name;
    private readonly int _delaySeconds;
    private readonly ushort _prefetchCount;

    private int _done;
    private int _nacks;

    public QueueWorker(
        IConnection connection,
        IConfiguration configuration,
        ILogger<QueueWorker> logger)
    {
        _connection = connection;
        _logger = logger;

        _name = configuration["Worker:Name"] ?? "W1";

        _delaySeconds =
            configuration.GetValue<int>("Worker:DelaySeconds", 2);

        var prefetch = configuration.GetValue<int>(
            "Worker:PrefetchCount", 1);

        if (prefetch < 1 || prefetch > ushort.MaxValue)
        {
            throw new InvalidOperationException(
                "Worker:PrefetchCount phai nam trong khoang 1-65535.");
        }

        _prefetchCount = (ushort)prefetch;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        await using var channel =
            await _connection.CreateChannelAsync();

        // Khai báo queue
        await channel.QueueDeclareAsync(
            queue: QueueNames.TaskQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        // Cấu hình Prefetch
        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: _prefetchCount,
            global: false);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, ea) =>
        {
            var json = Encoding.UTF8.GetString(ea.Body.Span);

            TaskMessage? task;

            // NHÁNH 1: Message không hợp lệ
            try
            {
                task = JsonSerializer.Deserialize<TaskMessage>(json);

                if (task is null ||
                    string.IsNullOrWhiteSpace(task.TaskId) ||
                    string.IsNullOrWhiteSpace(task.TaskName))
                {
                    throw new JsonException("TaskMessage khong hop le.");
                }
            }
            catch (JsonException)
            {
                Interlocked.Increment(ref _nacks);

                _logger.LogError(
                    "[{W}] Thong diep hong, tu choi (nack, requeue=false): {Body}",
                    _name,
                    json);

                await channel.BasicNackAsync(
                    ea.DeliveryTag,
                    multiple: false,
                    requeue: false);

                return;
            }

            // NHÁNH 2: Giả lập lỗi tạm thời
            if (task.TaskName.StartsWith(
                    "tam-thoi",
                    StringComparison.OrdinalIgnoreCase)
                && !ea.Redelivered)
            {
                Interlocked.Increment(ref _nacks);

                _logger.LogWarning(
                    "[{W}] {Id} loi tam thoi -> nack, requeue=true",
                    _name,
                    task.TaskId);

                await channel.BasicNackAsync(
                    ea.DeliveryTag,
                    multiple: false,
                    requeue: true);

                return;
            }

            // Xử lý công việc
            var delay = task.Priority >= 3
                ? 1
                : _delaySeconds;

            _logger.LogInformation(
                "[{W}] Nhan {Id} (uu tien {P}) -> dang xu ly {Delay}s...",
                _name,
                task.TaskId,
                task.Priority,
                delay);

            try
            {
                await Task.Delay(
                    TimeSpan.FromSeconds(delay),
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                return;
            }

            // NHÁNH 3: Xử lý thành công -> ACK
            await channel.BasicAckAsync(
                ea.DeliveryTag,
                multiple: false);

            var total = Interlocked.Increment(ref _done);

            _logger.LogInformation(
                "[{W}] Xong {Id} -> ack. Tong da xu ly: {Total}",
                _name,
                task.TaskId,
                total);
        };

        // Bắt đầu nhận message
        var consumerTag = await channel.BasicConsumeAsync(
            queue: QueueNames.TaskQueue,
            autoAck: false,
            consumer: consumer);

        _logger.LogInformation(
            "[{W}] Dang lang nghe queue {Queue}, prefetch={Prefetch}",
            _name,
            QueueNames.TaskQueue,
            _prefetchCount);

        try
        {
            await Task.Delay(
                Timeout.Infinite,
                stoppingToken);
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Host đang dừng
        }
        finally
        {
            await channel.BasicCancelAsync(consumerTag);

            _logger.LogInformation(
                "[{W}] Dung worker: {Done} viec xong, {Nack} lan nack",
                _name,
                _done,
                _nacks);
        }
    }
}
