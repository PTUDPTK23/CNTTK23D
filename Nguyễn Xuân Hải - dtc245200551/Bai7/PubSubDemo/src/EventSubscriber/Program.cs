using System.Collections.Concurrent;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var pattern = args.Length > 0 ? args[0] : "order.*";
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"EventSubscriber-{pattern}-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);
var queue = $"demo.subscriber.{pattern.Replace("*", "star").Replace("#", "hash")}";
await channel.QueueDeclareAsync(queue, durable: false, exclusive: true, autoDelete: true, arguments: null);
await channel.QueueBindAsync(queue, EventNames.Exchange, pattern);
var processedIds = new ConcurrentDictionary<string, byte>();
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, e) =>
{
    DemoEvent? evt;
    try { evt = JsonSerializer.Deserialize<DemoEvent>(e.Body.Span); }
    catch (JsonException) { evt = null; }
    if (evt is null)
    {
        await channel.BasicNackAsync(e.DeliveryTag, multiple: false, requeue: false);
        return;
    }

    // PT4: comment cả khối if dưới đây để thử xử lý trùng; khôi phục sau khi chụp.
    if (!processedIds.TryAdd(evt.EventId, 0))
    {
        Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Bo qua trung lap: {evt.EventId}");
        await channel.BasicAckAsync(e.DeliveryTag, multiple: false);
        return;
    }

    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Nhan: {evt.EventId} [{e.RoutingKey}] v{evt.Version} - {evt.Message}");
    await Task.Delay(500);
    await channel.BasicAckAsync(e.DeliveryTag, multiple: false);
};
await channel.BasicConsumeAsync(queue, autoAck: false, consumer: consumer);
Console.WriteLine($"{StudentInfo.Tag} Subscriber dang nghe: pattern={pattern}");
Console.WriteLine($"{StudentInfo.Tag} Queue: {queue}. Ctrl+C de dung.");
await Task.Delay(Timeout.InfiniteTimeSpan);
