using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace EduSubmit.Contracts;

internal static class GradingQueueConsumer
{
    public static async Task RunAsync(string name, Func<GradingJobMessage, bool, CancellationToken, Task> process)
    {
        using var stopping = new CancellationTokenSource();
        ConsoleCancelEventHandler cancel = (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            stopping.Cancel();
        };

        Console.CancelKeyPress += cancel;
        try
        {
            var factory = new ConnectionFactory
            {
                HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
                AutomaticRecoveryEnabled = true
            };

            await using var connection = await factory.CreateConnectionAsync(name, stopping.Token);
            await using var channel = await connection.CreateChannelAsync(cancellationToken: stopping.Token);
            await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false,
                autoDelete: false, cancellationToken: stopping.Token);
            await channel.BasicQosAsync(0, 1, global: false, cancellationToken: stopping.Token);

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += async (_, delivery) =>
            {
                GradingJobMessage? job;
                try
                {
                    job = JsonSerializer.Deserialize<GradingJobMessage>(delivery.Body.Span);
                }
                catch (JsonException)
                {
                    job = null;
                }

                if (job is null || job.SubmissionId <= 0 || string.IsNullOrWhiteSpace(job.StudentId) ||
                    job.Priority is < 1 or > 3)
                {
                    await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
                    Console.WriteLine($"[{name}] Thong diep hong, NACK requeue=false");
                    return;
                }

                try
                {
                    await process(job, delivery.Redelivered, stopping.Token);
                    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
                }
                catch (OperationCanceledException) when (stopping.IsCancellationRequested)
                {
                    // The unacknowledged delivery goes back to the queue when the channel closes.
                }
                catch (InvalidDataException exception)
                {
                    // PT1 leaves the first delivery unacknowledged so it can be observed in RabbitMQ.
                    Console.Error.WriteLine($"[{name}] Loi cham submission {job.SubmissionId}: {exception.Message}");
                    if (delivery.Redelivered)
                    {
                        await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
                        Console.WriteLine($"[{name}] NACK requeue=false cho submission {job.SubmissionId} da giao lai.");
                    }
                }
            };

            await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer: consumer,
                cancellationToken: stopping.Token);
            Console.WriteLine($"[{name}] Dang lang nghe {MessagingNames.GradingQueue}. Ctrl+C de dung.");
            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, stopping.Token);
            }
            catch (OperationCanceledException) when (stopping.IsCancellationRequested)
            {
                await channel.CloseAsync();
            }
        }
        finally
        {
            Console.CancelKeyPress -= cancel;
        }
    }
}
