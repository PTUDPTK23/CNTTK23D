using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var hostName = Environment.GetEnvironmentVariable("RabbitMQ_HostName") ?? "localhost";
var bindingPattern = args.Length > 0 && !string.IsNullOrWhiteSpace(args[0])
    ? args[0]
    : "order.*";

var processedIds = new ConcurrentDictionary<string, byte>();

var factory = new ConnectionFactory { HostName = hostName };

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.ExchangeDeclareAsync(
    exchange: EventNames.Exchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false);

var sanitizedPattern = bindingPattern
    .Replace("*", "star")
    .Replace("#", "hash")
    .Replace(".", "_");

var queueName = $"sub.{sanitizedPattern}";

await channel.QueueDeclareAsync(
    queue: queueName,
    durable: false,
    exclusive: true,
    autoDelete: true);

await channel.QueueBindAsync(
    queue: queueName,
    exchange: EventNames.Exchange,
    routingKey: bindingPattern);

Console.WriteLine($"[Subscriber] Pattern: '{bindingPattern}' | Queue: '{queueName}'");
Console.WriteLine("[Subscriber] Dang cho su kien... (Nhan Ctrl+C de dung)");

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, eventArgs) =>
{
    var json = Encoding.UTF8.GetString(eventArgs.Body.Span);
    DemoEvent? evt;

    try
    {
        evt = JsonSerializer.Deserialize<DemoEvent>(json);
        if (evt is null || string.IsNullOrWhiteSpace(evt.EventId))
            throw new JsonException("Payload rong hoac thieu EventId.");
    }
    catch (JsonException ex)
    {
        Console.WriteLine($"[!] Loi JSON: {ex.Message} | Body: {json}");
        await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: false);
        return;
    }

    if (!processedIds.TryAdd(evt.EventId, 0))
    {
        Console.WriteLine($"[SKIP] Bo qua su kien trung lap EventId={evt.EventId} | routingKey={eventArgs.RoutingKey}");
        await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
        return;
    }

    Console.WriteLine($"[->] Nhan [{eventArgs.RoutingKey}] EventId={evt.EventId} | v{evt.Version} | {evt.Message}");
    await Task.Delay(500);
    await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
    Console.WriteLine($"[OK] Da xu ly va ACK {evt.EventId}");
};

await channel.BasicConsumeAsync(
    queue: queueName,
    autoAck: false,
    consumer: consumer);

var tcs = new TaskCompletionSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    tcs.TrySetResult();
};
await tcs.Task;