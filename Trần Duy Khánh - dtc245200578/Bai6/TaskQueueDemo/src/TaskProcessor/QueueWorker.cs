using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskProcessor;

public class QueueWorker : BackgroundService
{
    private readonly IConnection _connection;
    private readonly string _name;
    private readonly int _delaySeconds;
    private readonly ushort _prefetchCount;
    private int _processedCount = 0;

    public QueueWorker(
        IConnection connection,
        IConfiguration configuration)
    {
        _connection = connection;

        _name = configuration["Worker:Name"] ?? "W1";

        _delaySeconds = configuration.GetValue<int>(
            "Worker:DelaySeconds", 2);

        _prefetchCount = configuration.GetValue<ushort>(
            "Worker:PrefetchCount", 1);
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        await using var channel =
            await _connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(
            queue: QueueNames.TaskQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: _prefetchCount,
            global: false);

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

            // Thong diep hong: tu choi
            if (task == null)
            {
                Console.WriteLine(
                    $"[{_name}] Thong diep hong, tu choi: {json}");

                await channel.BasicNackAsync(
                    ea.DeliveryTag, false, requeue: false);

                return;
            }

            // Loi tam thoi: tra lai hang doi
            if (task.TaskName.Contains("tam-thoi")
                && !ea.Redelivered)
            {
                Console.WriteLine(
                    $"[{_name}] {task.TaskId} loi tam thoi -> nack, requeue=true");

                await channel.BasicNackAsync(
                    ea.DeliveryTag, false, requeue: true);

                return;
            }

            string redelivered = ea.Redelivered
                ? " (GIAO LAI)" : "";

            Console.WriteLine(
                $"[{_name}] Nhan {task.TaskId}: {task.TaskName}{redelivered} -> dang xu ly {_delaySeconds}s...");

            try
            {
                await Task.Delay(
                    TimeSpan.FromSeconds(_delaySeconds),
                    stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            // Xu ly thanh cong: ACK
            await channel.BasicAckAsync(
                ea.DeliveryTag, multiple: false);

            _processedCount++;

            Console.WriteLine(
                $"[{_name}] Xong {task.TaskId} -> ack. Tong da xu ly: {_processedCount}");
        };

        await channel.BasicConsumeAsync(
            QueueNames.TaskQueue,
            autoAck: false,
            consumer: consumer);

        Console.WriteLine(
            $"[{_name}] Dang cho cong viec...");

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}