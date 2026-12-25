using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var bindingPattern = args.Length > 0 ? args[0] : "order.*";
var queueName = $"demo.subscriber.{bindingPattern.Replace("*", "star").Replace("#", "hash")}";
var processedIds = new ConcurrentDictionary<string, byte>();

var factory = new ConnectionFactory
{
    HostName = "localhost",
    UserName = "guest",
    Password = "guest",
    ClientProvidedName = $"EventSubscriber-{StudentInfo.Mssv}"
};

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.ExchangeDeclareAsync(
    exchange: EventNames.Exchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false,
    arguments: null);

await channel.QueueDeclareAsync(
    queue: queueName,
    durable: false,
    exclusive: true,
    autoDelete: true,
    arguments: null);

await channel.QueueBindAsync(
    queue: queueName,
    exchange: EventNames.Exchange,
    routingKey: bindingPattern,
    arguments: null);

Console.WriteLine(
    $"{StudentInfo.Tag} Đang nghe pattern={bindingPattern}, queue={queueName}");

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    var json = Encoding.UTF8.GetString(ea.Body.ToArray());
    var evt = JsonSerializer.Deserialize<DemoEvent>(json);

    if (evt is null)
    {
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
        return;
    }

    if (!processedIds.TryAdd(evt.EventId, 0))
    {
        Console.WriteLine($"{StudentInfo.Tag} Bỏ qua trùng lặp: {evt.EventId}");
        await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
        return;
    }

    Console.WriteLine(
        $"{StudentInfo.Tag} Nhận: {evt.EventId} [{ea.RoutingKey}] " +
        $"v{evt.Version} - {evt.Message}");

    await Task.Delay(500);
    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
};

await channel.BasicConsumeAsync(
    queue: queueName,
    autoAck: false,
    consumer: consumer);

await Task.Delay(Timeout.InfiniteTimeSpan);
