using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskProcessor;

public class QueueWorker(
    IConnection connection,
    IConfiguration configuration) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var name = configuration["Worker:Name"] ?? "W1";
        var delaySeconds = configuration.GetValue("Worker:DelaySeconds", 2);
        var prefetchCount = configuration.GetValue<ushort>("Worker:PrefetchCount", 1);

        var channel = await connection.CreateChannelAsync();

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
            try
            {
                var json = Encoding.UTF8.GetString(ea.Body.Span);
                var task = JsonSerializer.Deserialize<TaskMessage>(json);

                if (task is null)
                {
                    Console.WriteLine($"[{name}] Thong diep hong -> nack, requeue=false");
                    await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false);
                    return;
                }

                Console.WriteLine(
                    $"[{name}] Nhan {task.TaskId}: {task.TaskName} -> dang xu ly {delaySeconds}s...");

                await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);

                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                Console.WriteLine($"[{name}] Xong {task.TaskId} -> ack.");
            }
            catch (JsonException)
            {
                Console.WriteLine($"[{name}] JSON hong -> nack, requeue=false");
                await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[{name}] Loi tam thoi: {ex.Message} -> nack, requeue=true");
                await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: true);
            }
        };

        await channel.BasicConsumeAsync(
            QueueNames.TaskQueue,
            autoAck: false,
            consumer: consumer);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}