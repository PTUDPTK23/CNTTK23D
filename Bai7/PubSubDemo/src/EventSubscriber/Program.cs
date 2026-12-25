using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var pattern = args.Length > 0 ? args[0] : "order.*";
var hostName = Environment.GetEnvironmentVariable("RabbitMQ_HostName") ?? "localhost";
var queueName = $"demo.subscriber.{pattern.Replace("*", "star").Replace("#", "hash")}";
var factory = new ConnectionFactory { HostName = hostName, ClientProvidedName = $"EventSubscriber-{pattern}-{StudentInfo.Mssv}" };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);
await channel.QueueDeclareAsync(queueName, durable: false, exclusive: true, autoDelete: true);
await channel.QueueBindAsync(queueName, EventNames.Exchange, pattern);
Console.WriteLine($"{StudentInfo.Tag} Subscriber dang nghe exchange={EventNames.Exchange}, queue={queueName}, pattern={pattern}");
var processedIds = new ConcurrentDictionary<string, byte>();
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    var json = Encoding.UTF8.GetString(ea.Body.Span);
    DemoEvent? evt;
    try { evt = JsonSerializer.Deserialize<DemoEvent>(json); }
    catch (JsonException) { evt = null; }
    if (evt is null)
    {
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
        return;
    }
    if (!processedIds.TryAdd(evt.EventId, 0))
    {
        Console.WriteLine($"{StudentInfo.Tag} Bo qua trung lap: {evt.EventId}");
        await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
        return;
    }
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Nhan: {evt.EventId} [{ea.RoutingKey}] v{evt.Version} {evt.Message}");
    await Task.Delay(500);
    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
};
await channel.BasicConsumeAsync(queueName, autoAck: false, consumer);
Console.WriteLine($"{StudentInfo.Tag} Nhan Ctrl+C de dung.");
await Task.Delay(Timeout.InfiniteTimeSpan);

