using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
var factory = new ConnectionFactory
{
    HostName = hostName,
    ClientProvidedName = $"EventPublisher-{StudentInfo.Mssv}"
};

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.ExchangeDeclareAsync(
    exchange: EventNames.Exchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false,
    arguments: null);

string NextId() => $"EVT-{StudentInfo.Last4}-{Guid.NewGuid().ToString("N")[..6]}";

if (args.Length > 0 && args[0] == "dup")
{
    var duplicateId = NextId();
    await PublishAsync(RoutingKeys.OrderPaid, duplicateId, "Thanh toan don hang (ban dup 1)", "1.0");
    await PublishAsync(RoutingKeys.OrderPaid, duplicateId, "Thanh toan don hang (ban dup 2)", "1.0");
    Console.WriteLine($"{StudentInfo.Tag} Che do dup: da phat hai ban cung EventId={duplicateId}");
    return;
}

var keysToPublish = args.Length > 0
    ? new[] { args[0] }
    : RoutingKeys.All;

foreach (var key in keysToPublish)
{
    await PublishAsync(key, NextId(), $"Su kien {key}", "1.0");
}

Console.WriteLine($"{StudentInfo.Tag} Xong. Publisher khong biet ai da nhan - do la viec cua exchange.");

async Task PublishAsync(string routingKey, string eventId, string message, string version)
{
    var evt = new DemoEvent(eventId, routingKey, message, version, DateTimeOffset.UtcNow);
    var json = JsonSerializer.Serialize(evt);
    var body = Encoding.UTF8.GetBytes(json);
    var properties = new BasicProperties
    {
        ContentType = "application/json",
        MessageId = eventId,
        Type = routingKey,
        Persistent = true
    };

    await channel.BasicPublishAsync(
        exchange: EventNames.Exchange,
        routingKey: routingKey,
        mandatory: false,
        basicProperties: properties,
        body: body);

    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da phat {eventId} key={routingKey} ({body.Length} byte)");
}
