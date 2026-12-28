using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost",
    ClientProvidedName = $"Analytics.Worker-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange,
    ExchangeType.Topic, durable: true, autoDelete: false);
await channel.QueueDeclareAsync(MessagingNames.AnalyticsQueue,
    durable: true, exclusive: false, autoDelete: false);
await channel.QueueBindAsync(MessagingNames.AnalyticsQueue, MessagingNames.SubmissionEventsExchange,
    MessagingNames.SubmissionGradedRoutingKey);

// Một consumer tuần tự. Đếm một lần cho mỗi MessageId trong phiên chạy.
var counted = new HashSet<string>();
long total = 0;
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    try
    {
        var evt = JsonSerializer.Deserialize<SubmissionGradedEvent>(delivery.Body.Span);
        if (evt is null || evt.SubmissionId <= 0 || evt.Status != "Graded" || evt.Score is < 0 or > 10)
            throw new JsonException("Ket qua khong hop le");

        var key = delivery.BasicProperties.MessageId ?? $"graded-{evt.SubmissionId}";
        if (counted.Add(key))
        {
            total += evt.Score;
            StudentInfo.Log($"Analytics: submission {evt.SubmissionId} score={evt.Score} | " +
                $"da cham {counted.Count} bai, diem TB {(double)total / counted.Count:F2}");
        }
        await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
    }
    catch (JsonException)
    {
        await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
    }
};
await channel.BasicConsumeAsync(MessagingNames.AnalyticsQueue, autoAck: false, consumer: consumer);
StudentInfo.Log($"Analytics.Worker dang nghe {MessagingNames.SubmissionGradedRoutingKey}");
await Task.Delay(Timeout.InfiniteTimeSpan);
