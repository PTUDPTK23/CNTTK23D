using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var pattern = args.FirstOrDefault() ?? "order.*";
var deduplicate = !args.Contains("--allow-duplicates");
var queue = "demo.subscriber." + pattern.Replace("*", "star").Replace("#", "hash");
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"EventSubscriber-{pattern}-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);
await channel.QueueDeclareAsync(queue, durable: false, exclusive: true, autoDelete: true);
await channel.QueueBindAsync(queue, EventNames.Exchange, routingKey: pattern);
await channel.BasicQosAsync(0, 1, false);
var processedIds = new System.Collections.Concurrent.ConcurrentDictionary<string, byte>();
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    DemoEvent? evt;
    try
    {
        evt = JsonSerializer.Deserialize<DemoEvent>(delivery.Body.Span);
    }
    catch (JsonException)
    {
        evt = null;
    }
    if (evt is null || string.IsNullOrWhiteSpace(evt.EventId))
    {
        await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
        return;
    }
    if (deduplicate && !processedIds.TryAdd(evt.EventId, 0))
        Console.WriteLine($"{StudentInfo.Tag} Bo qua trung lap: {evt.EventId}");
    else
    {
        Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Nhan: {evt.EventId} [{delivery.RoutingKey}] v{evt.Version}");
        await Task.Delay(500);
    }
    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
};
await channel.BasicConsumeAsync(queue, autoAck: false, consumer: consumer);
Console.WriteLine($"{StudentInfo.Tag} Dang nghe {pattern} | {queue} | dedup={deduplicate}");
await Task.Delay(Timeout.Infinite);
