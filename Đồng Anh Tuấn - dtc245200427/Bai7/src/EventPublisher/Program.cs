using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var duplicateMode = args.Length > 0 && args[0] is "dup" or "--dup";
var factory = new ConnectionFactory { HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost" };
await using var connection = await factory.CreateConnectionAsync($"EventPublisher-{StudentInfo.Mssv}");
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);
var routes = duplicateMode
    ? new[] { (RoutingKeys.OrderPaid, "Thanh toan don hang (lan 1)") }
    : args.Length > 0
        ? new[] { (args[0], $"Su kien {args[0]} #1") }
        : new[]
        {
            (RoutingKeys.OrderCreated, "Su kien order.created"),
            (RoutingKeys.OrderPaid, "Su kien order.paid"),
            (RoutingKeys.OrderShipped, "Su kien order.shipped"),
            (RoutingKeys.UserRegistered, "Su kien user.registered"),
            (RoutingKeys.UserUpdated, "Su kien user.updated")
        };
foreach (var (key, message) in routes)
{
    var evt = new DemoEvent($"EVT-{StudentInfo.Last4}-{Guid.NewGuid():N}"[..15], key, message, "1.0", DateTimeOffset.UtcNow);
    var body = JsonSerializer.SerializeToUtf8Bytes(evt);
    var properties = new BasicProperties { ContentType = "application/json", MessageId = evt.EventId, Type = evt.EventType, Persistent = true };
    var copies = duplicateMode ? 2 : 1;
    for (var copy = 1; copy <= copies; copy++)
    {
        await channel.BasicPublishAsync(EventNames.Exchange, key, mandatory: false, properties, body);
        Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da phat {evt.EventId} key={key} ({body.Length} byte){(duplicateMode ? $" - ban sao {copy}" : "")}");
    }
}
