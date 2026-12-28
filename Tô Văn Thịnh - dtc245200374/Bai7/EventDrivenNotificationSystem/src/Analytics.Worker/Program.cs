using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var hostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost";
var port = int.TryParse(Environment.GetEnvironmentVariable("RabbitMq__Port"), out var configuredPort)
    ? configuredPort
    : 5672;
var workerName = $"Analytics.Worker-{StudentInfo.Mssv}";

using var shutdown = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    shutdown.Cancel();
};

var factory = new ConnectionFactory { HostName = hostName, Port = port };
await using var connection = await factory.CreateConnectionAsync(workerName, shutdown.Token);
await using var channel = await connection.CreateChannelAsync(cancellationToken: shutdown.Token);

await channel.ExchangeDeclareAsync(
    exchange: MessagingNames.SubmissionEventsExchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false,
    arguments: null,
    cancellationToken: shutdown.Token);
await channel.QueueDeclareAsync(
    queue: MessagingNames.AnalyticsQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null,
    cancellationToken: shutdown.Token);

foreach (var routingKey in new[]
{
    MessagingNames.SubmissionReceivedRoutingKey,
    MessagingNames.SubmissionGradedRoutingKey
})
{
    await channel.QueueBindAsync(
        queue: MessagingNames.AnalyticsQueue,
        exchange: MessagingNames.SubmissionEventsExchange,
        routingKey: routingKey,
        arguments: null,
        cancellationToken: shutdown.Token);
}

await channel.BasicQosAsync(0, prefetchCount: 1, global: false, cancellationToken: shutdown.Token);

var receivedCount = 0;
var gradedCount = 0;
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    try
    {
        if (delivery.RoutingKey == MessagingNames.SubmissionReceivedRoutingKey)
        {
            var receivedEvent = JsonSerializer.Deserialize<SubmissionReceivedEvent>(delivery.Body.Span)
                ?? throw new JsonException("Missing submission.received event.");
            receivedCount++;
            Console.WriteLine($"[{DateTimeOffset.Now:HH:mm:ss.fff}] [{StudentInfo.Mssv}] {delivery.RoutingKey}");
            Console.WriteLine(JsonSerializer.Serialize(receivedEvent));
        }
        else if (delivery.RoutingKey == MessagingNames.SubmissionGradedRoutingKey)
        {
            var gradedEvent = JsonSerializer.Deserialize<SubmissionGradedEvent>(delivery.Body.Span)
                ?? throw new JsonException("Missing submission.graded event.");
            gradedCount++;
            Console.WriteLine($"[{DateTimeOffset.Now:HH:mm:ss.fff}] [{StudentInfo.Mssv}] {delivery.RoutingKey}");
            Console.WriteLine(JsonSerializer.Serialize(gradedEvent));
        }
        else
        {
            await channel.BasicNackAsync(
                delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken: shutdown.Token);
            Console.Error.WriteLine($"[{StudentInfo.Mssv}] Bo qua routing key khong ho tro: {delivery.RoutingKey}");
            return;
        }

        Console.WriteLine($"[{StudentInfo.Mssv}] Thong ke: da nhan {receivedCount} bai, da cham {gradedCount} bai");
        await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: shutdown.Token);
    }
    catch (JsonException exception)
    {
        await channel.BasicNackAsync(
            delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken: shutdown.Token);
        Console.Error.WriteLine($"[{StudentInfo.Mssv}] Tu choi event hong: {exception.Message}");
    }
};

try
{
    await channel.BasicConsumeAsync(
        queue: MessagingNames.AnalyticsQueue,
        autoAck: false,
        consumer: consumer,
        cancellationToken: shutdown.Token);
    Console.WriteLine($"[{StudentInfo.Mssv}] Dang nghe {MessagingNames.AnalyticsQueue}");
    Console.WriteLine($"[{StudentInfo.Mssv}] Bind: {MessagingNames.SubmissionReceivedRoutingKey}, {MessagingNames.SubmissionGradedRoutingKey}");
    Console.WriteLine("Nhan Ctrl+C de dung Analytics.Worker.");
    await Task.Delay(Timeout.InfiniteTimeSpan, shutdown.Token);
}
catch (OperationCanceledException) when (shutdown.IsCancellationRequested)
{
}
