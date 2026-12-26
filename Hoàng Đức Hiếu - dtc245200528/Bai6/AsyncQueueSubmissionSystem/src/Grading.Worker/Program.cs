using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var host = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
var name = Environment.GetEnvironmentVariable("WORKER_NAME") ?? $"W{Environment.ProcessId}";
var delaySeconds = int.TryParse(Environment.GetEnvironmentVariable("GRADING_DELAY_SECONDS"), out var delay) ? delay : 2;
var crashOnce = string.Equals(Environment.GetEnvironmentVariable("CRASH_ONCE"), "true", StringComparison.OrdinalIgnoreCase);
var factory = new ConnectionFactory { HostName = host, AutomaticRecoveryEnabled = true };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false, autoDelete: false,
    arguments: new Dictionary<string, object?> { ["x-max-priority"] = 3 });
await channel.ExchangeDeclareAsync(MessagingNames.NotificationExchange, ExchangeType.Fanout, durable: true);
await channel.BasicQosAsync(0, 1, false);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    try
    {
        var job = JsonSerializer.Deserialize<GradingJobMessage>(Encoding.UTF8.GetString(delivery.Body.Span));
        if (job is null)
        {
            await channel.BasicNackAsync(delivery.DeliveryTag, false, false);
            return;
        }

        Console.WriteLine($"[{name}] Received {job.SubmissionId}, priority={job.Priority}, redelivered={delivery.Redelivered}");
        if (crashOnce && !delivery.Redelivered)
        {
            Console.WriteLine($"[{name}] Simulating worker crash before ACK");
            Environment.FailFast("CRASH_ONCE demonstration");
        }

        await Task.Delay(TimeSpan.FromSeconds(Math.Max(0, delaySeconds)));
        var score = job.AnswerText.Length >= 80 ? 10 : job.AnswerText.Length >= 40 ? 8 : job.AnswerText.Length >= 12 ? 6 : 3;
        var completed = new GradingCompletedMessage(job.SubmissionId, job.AssignmentId, job.StudentId, score, name, DateTimeOffset.UtcNow);
        var properties = new BasicProperties { Persistent = true, ContentType = "application/json" };
        await channel.BasicPublishAsync(MessagingNames.NotificationExchange, string.Empty, false, properties, JsonSerializer.SerializeToUtf8Bytes(completed));
        await channel.BasicAckAsync(delivery.DeliveryTag, false);
        Console.WriteLine($"[{name}] ACK {job.SubmissionId}, score={score}");
    }
    catch (JsonException ex)
    {
        Console.WriteLine($"[{name}] Invalid message: {ex.Message}");
        await channel.BasicNackAsync(delivery.DeliveryTag, false, false);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[{name}] Temporary error: {ex.Message}");
        await channel.BasicNackAsync(delivery.DeliveryTag, false, true);
    }
};

await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer);
Console.WriteLine($"[{name}] Listening on {MessagingNames.GradingQueue}. Ctrl+C to stop.");
await Task.Delay(Timeout.InfiniteTimeSpan);
