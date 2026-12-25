???using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var factory = new ConnectionFactory { HostName = "localhost" };
await using var connection = await factory.CreateConnectionAsync($"EventPublisher-{StudentInfo.Mssv}");
await using var channel = await connection.CreateChannelAsync();

await channel.ExchangeDeclareAsync(
    exchange: EventNames.Exchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false);

var mode = args.Length > 0 ? args[0] : "normal";

if (mode == "dup")
{
    var evt = new DemoEvent(
        EventId: $"EVT-{StudentInfo.Last4}-{Guid.NewGuid().ToString("N")[..6]}",
        EventType: RoutingKeys.OrderCreated,
        Message: $"{StudentInfo.Tag} Don hang trung lap #999",
        Version: "1.0",
        Timestamp: DateTimeOffset.UtcNow);

    for (int i = 1; i <= 2; i++)
    {
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evt));
        await channel.BasicPublishAsync(
            exchange: EventNames.Exchange,
            routingKey: RoutingKeys.OrderCreated,
            body: body);
        Console.WriteLine($"{StudentInfo.Tag} [Lan {i}] Da phat: {evt.EventId} ({RoutingKeys.OrderCreated})");
    }
    return;
}

var eventsToPublish = mode == "normal"
    ? new[]
    {
        (RoutingKeys.OrderCreated, "Tao don hang #101"),
        (RoutingKeys.OrderPaid, "Thanh toan don hang #101"),
        (RoutingKeys.OrderShipped, "Giao don hang #101"),
        (RoutingKeys.UserRegistered, "Dang ky nguoi dung moi"),
        (RoutingKeys.UserUpdated, "Cap nhat ho so nguoi dung")
    }
    : new[] { (mode, $"Su kien tuy chinh voi khoa {mode}") };

foreach (var (routingKey, msg) in eventsToPublish)
{
    var evt = new DemoEvent(
        EventId: $"EVT-{StudentInfo.Last4}-{Guid.NewGuid().ToString("N")[..6]}",
        EventType: routingKey,
        Message: $"{StudentInfo.Tag} {msg}",
        Version: "1.0",
        Timestamp: DateTimeOffset.UtcNow);

    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evt));
    await channel.BasicPublishAsync(
        exchange: EventNames.Exchange,
        routingKey: routingKey,
        body: body);

    Console.WriteLine($"{StudentInfo.Tag} Da phat [{routingKey}]: {evt.EventId} - {msg}");
    await Task.Delay(300);
}