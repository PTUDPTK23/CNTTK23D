using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var bindingPattern = args.Length > 0 ? args[0] : "order.*";
var queueName = $"demo.subscriber.{bindingPattern.Replace("*", "star").Replace("#", "hash")}";
var processedIds = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);
var factory = new ConnectionFactory { HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost" };
await using var connection = await factory.CreateConnectionAsync($"Grading.Worker-{StudentInfo.Mssv}");
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);
await channel.QueueDeclareAsync(queueName, durable: false, exclusive: true, autoDelete: true);
await channel.QueueBindAsync(queueName, EventNames.Exchange, bindingPattern);
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    DemoEvent? evt;
    try { evt = JsonSerializer.Deserialize<DemoEvent>(Encoding.UTF8.GetString(delivery.Body.Span)); }
    catch (JsonException) { evt = null; }
    if (evt is null)
    {
        await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
        Console.WriteLine($"{StudentInfo.Tag} JSON hong -> nack, requeue=false");
        return;
    }
    if (!processedIds.TryAdd(evt.EventId, 0))
    {
        Console.WriteLine($"{StudentInfo.Tag} Bo qua trung lap: {evt.EventId}");
        await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        return;
    }
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Nhan: {evt.EventId} [{delivery.RoutingKey}] v{evt.Version} - {evt.Message}");
    await Task.Delay(500);
    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
};
await channel.BasicConsumeAsync(queueName, autoAck: false, consumer);
Console.WriteLine($"{StudentInfo.Tag} Dang nghe {queueName}, binding={bindingPattern}. Ctrl+C de dung.");
await Task.Delay(Timeout.InfiniteTimeSpan);

