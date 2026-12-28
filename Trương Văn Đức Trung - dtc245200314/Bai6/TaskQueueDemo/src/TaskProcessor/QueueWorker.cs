using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskProcessor;

public sealed class QueueWorker(IConnection connection, IConfiguration config) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        string name = config["Worker:Name"] ?? "W1";
        int delay = config.GetValue("Worker:DelaySeconds", 2);
        ushort prefetch = config.GetValue<ushort>("Worker:PrefetchCount", 1);
        int done = 0, nacks = 0;
        void Log(string text) => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{name}] {text}");

        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(QueueNames.TaskQueue, true, false, false, cancellationToken: stoppingToken);
        await channel.BasicQosAsync(0, prefetch, false, stoppingToken);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            TaskMessage? task;
            try { task = JsonSerializer.Deserialize<TaskMessage>(delivery.Body.Span); }
            catch (JsonException) { task = null; }

            if (task == null || string.IsNullOrWhiteSpace(task.TaskId) ||
                string.IsNullOrWhiteSpace(task.TaskName) || task.Priority is < 1 or > 3)
            {
                await channel.BasicNackAsync(delivery.DeliveryTag, false, false);
                nacks++;
                Log("Thong diep hong -> nack requeue=false");
                return;
            }

            // Chi mo phong loi tam o lan giao dau, tranh vong lap requeue.
            if (task.TaskName.StartsWith("tam-thoi", StringComparison.Ordinal) && !delivery.Redelivered)
            {
                await channel.BasicNackAsync(delivery.DeliveryTag, false, true);
                nacks++;
                Log($"{task.TaskId} loi tam thoi -> nack requeue=true");
                return;
            }

            int seconds = task.Priority == 3 ? 1 : delay;
            string flag = delivery.Redelivered ? " GIAO LAI" : "";
            Log($"Nhan {task.TaskId} {task.TaskName}, uu tien {task.Priority}{flag} ({seconds}s)");
            try { await Task.Delay(TimeSpan.FromSeconds(seconds), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            await channel.BasicAckAsync(delivery.DeliveryTag, false);
            Log($"Xong {task.TaskId} -> ack. Tong {++done}, nack {nacks}");
        };
        await channel.BasicConsumeAsync(QueueNames.TaskQueue, autoAck: false, consumer, stoppingToken);
        Log($"Lang nghe {QueueNames.TaskQueue}, prefetch={prefetch}");
        try { await Task.Delay(Timeout.Infinite, stoppingToken); }
        finally { Log($"Dung worker: {done} viec xong, {nacks} lan nack"); }
    }
}
