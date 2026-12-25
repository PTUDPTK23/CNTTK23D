using System.Collections.Concurrent;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;
using static EventContracts.StudentInfo;

var pattern = args.FirstOrDefault() ?? "order.*";
var queue = "demo.subscriber." + pattern.Replace("*", "star").Replace("#", "hash");
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"EventSubscriber-{pattern}-{Mssv}"
};
try
{
    await using var connection = await factory.CreateConnectionAsync();
    await using var channel = await connection.CreateChannelAsync();
    await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, true, false);
    await channel.QueueDeclareAsync(queue, durable: false, exclusive: true, autoDelete: true);
    await channel.QueueBindAsync(queue, EventNames.Exchange, pattern);
    await channel.BasicQosAsync(0, 1, false);
    var seen = new ConcurrentDictionary<string, byte>();
    var consumer = new AsyncEventingBasicConsumer(channel);
    int count = 0;
    consumer.ReceivedAsync += async (_, delivery) =>
    {
        DemoEvent? ev;
        try { ev = JsonSerializer.Deserialize<DemoEvent>(delivery.Body.Span); }
        catch (JsonException) { ev = null; }
        if (ev == null || string.IsNullOrWhiteSpace(ev.EventId) || string.IsNullOrWhiteSpace(ev.EventType))
        {
            await channel.BasicNackAsync(delivery.DeliveryTag, false, false);
            Log("JSON khong hop le, nack requeue=false");
            return;
        }
        if (!seen.TryAdd(ev.EventId, 0))
        {
            Log($"Bo qua trung lap {ev.EventId}");
            await channel.BasicAckAsync(delivery.DeliveryTag, false);
            return;
        }
        Log($"Nhan {delivery.RoutingKey} {ev.EventId} v{ev.Version} ({++count})");
        await channel.BasicAckAsync(delivery.DeliveryTag, false);
    };
    await channel.BasicConsumeAsync(queue, autoAck: false, consumer);
    Log($"Bind {pattern} -> {queue}");
    using var stop = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
    try { await Task.Delay(Timeout.Infinite, stop.Token); }
    catch (OperationCanceledException) when (stop.IsCancellationRequested) { Log($"Da xu ly {count} su kien."); }
    return 0;
}
catch (OperationInterruptedException ex)
{
    Log($"RabbitMQ {ex.ShutdownReason?.ReplyCode}: {ex.ShutdownReason?.ReplyText}");
    return 1;
}
catch (Exception ex) when (ex is RabbitMQClientException or IOException)
{
    Log($"{ex.GetType().Name}: {ex.Message}");
    return 1;
}
