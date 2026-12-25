using System.Collections.Concurrent;
using RabbitMQ.Client.Events;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var pattern = args.FirstOrDefault() ?? "order.*";
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"EventSubscriber-{pattern}-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);

var queue = (await channel.QueueDeclareAsync("", durable: false, exclusive: true, autoDelete: true)).QueueName;
await channel.QueueBindAsync(queue, EventNames.Exchange, pattern);
Console.WriteLine($"{StudentInfo.Tag} {queue} bind {pattern}");

var processedIds = new ConcurrentDictionary<string, byte>();
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    DemoEvent? evt;
    try { evt = JsonSerializer.Deserialize<DemoEvent>(delivery.Body.Span); }
    catch (JsonException) { evt = null; }
    if (evt is null || string.IsNullOrEmpty(evt.EventId))
    {
        await channel.BasicNackAsync(delivery.DeliveryTag, false, false);
        return;
    }
    if (!processedIds.TryAdd(evt.EventId, 0))
    {
        Console.WriteLine($"{StudentInfo.Tag} Bo qua trung {evt.EventId}");
        await channel.BasicAckAsync(delivery.DeliveryTag, false);
        return;
    }
    Console.WriteLine($"{StudentInfo.Tag} Nhan {evt.EventId} [{delivery.RoutingKey}] v{evt.Version} - {evt.Message}");
    await channel.BasicAckAsync(delivery.DeliveryTag, false);
};
await channel.BasicConsumeAsync(queue, false, consumer);
await Task.Delay(Timeout.Infinite);
