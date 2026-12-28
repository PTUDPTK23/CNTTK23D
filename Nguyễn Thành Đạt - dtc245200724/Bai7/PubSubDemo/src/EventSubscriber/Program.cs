using Bai7.Common;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var pattern = args.FirstOrDefault() ?? "order.*";
var dedup = !args.Contains("--no-dedup", StringComparer.Ordinal);
var queueName = $"demo.subscriber.{pattern.Replace("*", "star").Replace("#", "hash")}";
var processedIds = new HashSet<string>(StringComparer.Ordinal);

using var stopping = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stopping.Cancel(); };

await using var connection = await Broker.ConnectAsync($"EventSubscriber-{pattern}", stopping.Token);
await using var channel = await connection.CreateChannelAsync(cancellationToken: stopping.Token);
await Broker.DeclareTopicAsync(channel, EventNames.Exchange, stopping.Token);
await channel.QueueDeclareAsync(queueName, durable: false, exclusive: true, autoDelete: true,
    cancellationToken: stopping.Token);
await channel.QueueBindAsync(queueName, EventNames.Exchange, pattern, cancellationToken: stopping.Token);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    var evt = Broker.Read<DemoEvent>(delivery.Body);
    if (evt is null || string.IsNullOrWhiteSpace(evt.EventId))
    {
        await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
        Console.WriteLine($"{StudentInfo.Tag} JSON hong, NACK.");
        return;
    }

    if (dedup && !processedIds.Add(evt.EventId))
        Console.WriteLine($"{StudentInfo.Tag} [{pattern}] Bo qua trung lap: {evt.EventId}");
    else
        Console.WriteLine($"{StudentInfo.Tag} [{pattern}] Nhan: {evt.EventId} [{delivery.RoutingKey}] v{evt.Version} - {evt.Message}");

    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
};

await channel.BasicConsumeAsync(queueName, autoAck: false, consumer: consumer, cancellationToken: stopping.Token);
Console.WriteLine($"{StudentInfo.Tag} Subscriber dang lang nghe: exchange={EventNames.Exchange}, queue={queueName}, pattern={pattern}, dedup={dedup}");

try
{
    await Task.Delay(Timeout.InfiniteTimeSpan, stopping.Token);
}
catch (OperationCanceledException) when (stopping.IsCancellationRequested)
{
}
