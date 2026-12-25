using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var pattern = args.FirstOrDefault() ?? "order.*";
var deduplicate = !args.Contains("--allow-duplicates");
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "127.0.0.1",
    ClientProvidedName = $"EventSubscriber-{pattern}-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true);
var queue = $"demo.subscriber.{pattern.Replace("*", "star").Replace("#", "hash")}";
await channel.QueueDeclareAsync(queue, durable: false, exclusive: true, autoDelete: true);
await channel.QueueBindAsync(queue, EventNames.Exchange, pattern);

var seen = new Dictionary<string, byte>();
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    DemoEvent? message;
    try { message = JsonSerializer.Deserialize<DemoEvent>(delivery.Body.Span); }
    catch (JsonException) { message = null; }
    if (message is null || string.IsNullOrWhiteSpace(message.EventId))
    {
        await channel.BasicNackAsync(delivery.DeliveryTag, false, false);
        return;
    }
    if (deduplicate && !seen.TryAdd(message.EventId, 0))
        Console.WriteLine($"{StudentInfo.Tag} Bo qua trung lap: {message.EventId}");
    else
        Console.WriteLine($"{StudentInfo.Tag} Nhan: {message.EventId} [{delivery.RoutingKey}] v{message.Version}");
    await channel.BasicAckAsync(delivery.DeliveryTag, false);
};
await channel.BasicConsumeAsync(queue, false, consumer);
Console.WriteLine($"{StudentInfo.Tag} Dang nghe {pattern} | {queue}");
await Task.Delay(Timeout.InfiniteTimeSpan);
