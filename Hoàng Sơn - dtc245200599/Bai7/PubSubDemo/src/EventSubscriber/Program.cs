using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var pattern = args.FirstOrDefault() ?? "order.*";
var factory = new ConnectionFactory {
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"EventSubscriber-{pattern}-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);
var queue = $"demo.subscriber.{pattern.Replace("*", "star").Replace("#", "hash")}";
await channel.QueueDeclareAsync(queue, durable: false, exclusive: true, autoDelete: true);
await channel.QueueBindAsync(queue, EventNames.Exchange, pattern);
Console.WriteLine($"{StudentInfo.Tag} Subscriber pattern={pattern}, queue={queue}");
if (args.Contains("--bind-only"))
{
    Console.WriteLine($"{StudentInfo.Tag} Queue bound, chua nhan tin. Nhan Enter de dung.");
    Console.ReadLine();
    return;
}
var processedIds = new ConcurrentDictionary<string, byte>();
var disableDeduplication = Environment.GetEnvironmentVariable("DEMO_DISABLE_DEDUPE") == "1";
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, e) => {
    var evt = JsonSerializer.Deserialize<DemoEvent>(Encoding.UTF8.GetString(e.Body.Span));
    if (evt is null) { await channel.BasicNackAsync(e.DeliveryTag, false, false); return; }
    if (!disableDeduplication && !processedIds.TryAdd(evt.EventId, 0)) {
        Console.WriteLine($"{StudentInfo.Tag} Bo qua trung lap: {evt.EventId}");
        await channel.BasicAckAsync(e.DeliveryTag, false);
        return;
    }
    Console.WriteLine($"{StudentInfo.Tag} Nhan: {evt.EventId} [{e.RoutingKey}] v{evt.Version} - {evt.Message}");
    await Task.Delay(500);
    await channel.BasicAckAsync(e.DeliveryTag, false);
    Console.WriteLine($"{StudentInfo.Tag} ACK: {evt.EventId}");
};
await channel.BasicConsumeAsync(queue, false, consumer);
Console.WriteLine($"{StudentInfo.Tag} Nhan Ctrl+C de dung.");
await Task.Delay(Timeout.InfiniteTimeSpan);