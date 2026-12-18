using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskProcessor;

public class QueueWorker(IConnection connection,
    IConfiguration configuration) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)

    {
   var workerName = configuration["Worker:Name"] ?? "W1";

int delaySeconds = configuration.GetValue<int>(
    "Worker:DelaySeconds", 2);

ushort prefetchCount = configuration.GetValue<ushort>(
    "Worker:PrefetchCount", 1);

int processedCount = 0;

await using var channel = await connection.CreateChannelAsync();

await channel.QueueDeclareAsync(
    QueueNames.TaskQueue,
    durable: true,
    exclusive: false,
    autoDelete: false);

await channel.BasicQosAsync(
    prefetchSize: 0,
    prefetchCount: prefetchCount,
    global: false);

var consumer = new AsyncEventingBasicConsumer(channel);
       consumer.ReceivedAsync += async (_, ea) =>
{
    var json = Encoding.UTF8.GetString(ea.Body.Span);
    var tag = ea.DeliveryTag;

    TaskMessage? task;

    try
    {
        task = JsonSerializer.Deserialize<TaskMessage>(json);
    }
    catch (JsonException)
    {
        task = null;
    }

    // Trường hợp 1: Thông điệp hỏng
    if (task is null || string.IsNullOrWhiteSpace(task.TaskName))
    {
        Console.WriteLine(
            $"[{workerName}] Thong diep hong, tu choi " +
            $"(nack, requeue=false): {json}");

        await channel.BasicNackAsync(
            tag, multiple: false, requeue: false);

        return;
    }

    // Trường hợp 2: Lỗi tạm thời
    if (task.TaskName.Contains("tam-thoi") && !ea.Redelivered)
    {
        Console.WriteLine(
            $"[{workerName}] {task.TaskId} loi tam thoi " +
            "-> nack, requeue=true (tra lai hang doi)");

        await channel.BasicNackAsync(
            tag, multiple: false, requeue: true);

        return;
    }

    // Trường hợp 3: Xử lý thành công
    var redelivered = ea.Redelivered ? " (GIAO LAI)" : "";

    Console.WriteLine(
        $"[{workerName}] Nhan {task.TaskId}: " +
        $"{task.TaskName}{redelivered} -> dang xu ly 2s...");

    await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);

    await channel.BasicAckAsync(tag, multiple: false);

    processedCount++;

    Console.WriteLine(
        $"[{workerName}] Xong {task.TaskId} -> ack. " +
        $"Tong da xu ly: {processedCount}");
};

        await channel.BasicConsumeAsync(QueueNames.TaskQueue,
            autoAck: false, consumer: consumer); // (4)

        await Task.Delay(Timeout.Infinite, stoppingToken); // (5)
    }
}