using System.Text.Json;
using RabbitMQ.Client.Events;
using EventContracts;
using RabbitMQ.Client;

var pattern = args.FirstOrDefault() ?? "order.*";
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
await channel.QueueBindAsync(queue, EventNames.Exchange, pattern);
Console.WriteLine($"{StudentInfo.Tag} {EventNames.Exchange} | pattern={pattern}");
Console.WriteLine($"{StudentInfo.Tag} Queue: {queue}");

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
        Console.Error.WriteLine($"{StudentInfo.Tag} Tin khong hop le");
        await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
        return;
    }

    Console.WriteLine($"{StudentInfo.Tag} {DateTime.Now:HH:mm:ss} Nhan: {evt.EventId} [{delivery.RoutingKey}] v{evt.Version}");
    await Task.Delay(500);
    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
};

await channel.BasicConsumeAsync(queue, autoAck: false, consumer: consumer);
Console.WriteLine($"{StudentInfo.Tag} Dang nghe (Ctrl+C de dung)");
await Task.Delay(Timeout.InfiniteTimeSpan);
