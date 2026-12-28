using System.Collections.Concurrent;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var pattern = args.FirstOrDefault() ?? "order.*";
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"EventSubscriber-{pattern}-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true);

var queue = $"demo.subscriber.{pattern.Replace("*", "star").Replace("#", "hash")}";
await channel.QueueDeclareAsync(queue, durable: false, exclusive: true, autoDelete: true);
await channel.QueueBindAsync(queue, EventNames.Exchange, pattern);
Console.WriteLine($"{StudentInfo.Tag} Queue: {queue}, pattern={pattern}");

// shortcut: chỉ nhớ mã trong phiên này, cần kho bền nếu phải chống trùng sau khi khởi động lại.
var processedIds = new ConcurrentDictionary<string, byte>();
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, e) =>
{
    DemoEvent? evt;
    try { evt = JsonSerializer.Deserialize<DemoEvent>(e.Body.Span); }
    catch (JsonException) { evt = null; }
    if (evt is null || string.IsNullOrWhiteSpace(evt.EventId) || evt.EventType != e.RoutingKey)
    {
        await channel.BasicNackAsync(e.DeliveryTag, multiple: false, requeue: false);
        return;
    }

    if (!processedIds.TryAdd(evt.EventId, 0))
    {
        Console.WriteLine($"{StudentInfo.Tag} Bo qua trung lap: {evt.EventId}");
        await channel.BasicAckAsync(e.DeliveryTag, multiple: false);
        return;
    }

    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Nhan: {evt.EventId} [{e.RoutingKey}] v{evt.Version} - {evt.Message}");
    await Task.Delay(500);
    await channel.BasicAckAsync(e.DeliveryTag, multiple: false);
};
await channel.BasicConsumeAsync(queue, autoAck: false, consumer);
Console.WriteLine($"{StudentInfo.Tag} Dang nghe {EventNames.Exchange}. Ctrl+C de dung.");
await Task.Delay(Timeout.Infinite);
