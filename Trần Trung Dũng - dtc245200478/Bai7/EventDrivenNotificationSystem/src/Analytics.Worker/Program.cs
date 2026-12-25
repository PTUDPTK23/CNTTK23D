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

string[] keys = [MessagingNames.SubmissionReceivedRoutingKey, MessagingNames.SubmissionGradedRoutingKey];
foreach (var key in keys)
    await channel.QueueBindAsync(MessagingNames.AnalyticsQueue, MessagingNames.SubmissionEventsExchange, key);

// MessageId gắn với job ban đầu, giữ nguyên khi worker chấm lại sau sự cố.
var counted = new HashSet<string>();
int received = 0, graded = 0;
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    try
    {
        var isReceived = delivery.RoutingKey == MessagingNames.SubmissionReceivedRoutingKey;
        int? id = isReceived
            ? JsonSerializer.Deserialize<SubmissionReceivedEvent>(delivery.Body.Span)?.SubmissionId
            : JsonSerializer.Deserialize<SubmissionGradedEvent>(delivery.Body.Span)?.SubmissionId;
        if (id is null or <= 0) throw new JsonException("Thieu ma bai nop");

        var key = delivery.BasicProperties.MessageId ?? $"{delivery.RoutingKey}-{id}";
        if (counted.Add(key))
        {
            if (isReceived) received++;
            else graded++;
            StudentInfo.Log($"{delivery.RoutingKey} | submission {id}");
            StudentInfo.Log($"Thong ke: da nhan {received} bai, da cham {graded} bai");
        }
        await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
    }
    catch (JsonException)
    {
        await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
    }
};
await channel.BasicConsumeAsync(MessagingNames.AnalyticsQueue, autoAck: false, consumer: consumer);
StudentInfo.Log($"Analytics.Worker dang nghe {string.Join(" + ", keys)}");
await Task.Delay(Timeout.InfiniteTimeSpan);
