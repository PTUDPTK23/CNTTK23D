???using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var bindingPattern = args.Length > 0 ? args[0] : "#";
var processedIds = new ConcurrentDictionary<string, byte>();

var factory = new ConnectionFactory { HostName = "localhost" };
await using var connection = await factory.CreateConnectionAsync($"EventSubscriber-{bindingPattern}-{StudentInfo.Mssv}");
await using var channel = await connection.CreateChannelAsync();

await channel.ExchangeDeclareAsync(
    exchange: EventNames.Exchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false);

var queueDeclareResult = await channel.QueueDeclareAsync(
    queue: string.Empty,
    durable: false,
    exclusive: true,
    autoDelete: true);

await channel.QueueBindAsync(
    queue: queueDeclareResult.QueueName,
    exchange: EventNames.Exchange,
    routingKey: bindingPattern);

Console.WriteLine($"{StudentInfo.Tag} Dang lang nghe voi pattern: '{bindingPattern}' (Queue: {queueDeclareResult.QueueName})");

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    var json = Encoding.UTF8.GetString(ea.Body.ToArray());
    var evt = JsonSerializer.Deserialize<DemoEvent>(json);

    if (evt is not null)
    {
        if (!processedIds.TryAdd(evt.EventId, 0))
        {
            Console.WriteLine($"{StudentInfo.Tag} Bo qua trung lap: {evt.EventId}");
            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
            return;
        }

        Console.WriteLine($"{StudentInfo.Tag} Nhan [{ea.RoutingKey}] | {evt.EventId} | {evt.Message}");
    }

    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
};

await channel.BasicConsumeAsync(
    queue: queueDeclareResult.QueueName,
    autoAck: false,
    consumer: consumer);

Console.ReadLine();