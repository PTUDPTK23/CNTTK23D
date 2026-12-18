using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var host = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
var factory = new ConnectionFactory { HostName = host, AutomaticRecoveryEnabled = true };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(MessagingNames.NotificationExchange, ExchangeType.Fanout, durable: true);
await channel.QueueDeclareAsync(MessagingNames.NotificationQueue, durable: true, exclusive: false, autoDelete: false);
await channel.QueueBindAsync(MessagingNames.NotificationQueue, MessagingNames.NotificationExchange, string.Empty);
await channel.BasicQosAsync(0, 1, false);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    try
    {
        var result = JsonSerializer.Deserialize<GradingCompletedMessage>(Encoding.UTF8.GetString(delivery.Body.Span));
        if (result is null)
        {
            await channel.BasicNackAsync(delivery.DeliveryTag, false, false);
            return;
        }
        Console.WriteLine($"Notification: submission={result.SubmissionId}, student={result.StudentId}, score={result.Score}, gradedBy={result.WorkerName}");
        await channel.BasicAckAsync(delivery.DeliveryTag, false);
    }
    catch (JsonException)
    {
        await channel.BasicNackAsync(delivery.DeliveryTag, false, false);
    }
};

await channel.BasicConsumeAsync(MessagingNames.NotificationQueue, autoAck: false, consumer);
Console.WriteLine($"Notification worker listening on {MessagingNames.NotificationQueue}");
await Task.Delay(Timeout.InfiniteTimeSpan);
