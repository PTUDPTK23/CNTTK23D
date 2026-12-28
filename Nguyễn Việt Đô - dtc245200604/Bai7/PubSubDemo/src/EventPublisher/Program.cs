using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var mode = args.FirstOrDefault() ?? "all";
var count = 1;
if (args.Length > 2 || (args.Length == 2 && (!int.TryParse(args[1], out count) || count <= 0))
    || string.IsNullOrWhiteSpace(mode) || System.Text.Encoding.UTF8.GetByteCount(mode) > 255)
{
    Console.Error.WriteLine("Dung: EventPublisher [all | dup | v2 | routing-key [so-luong-duong]]");
    return 1;
}

var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"EventPublisher-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true);

switch (mode)
{
    case "all":
        foreach (var key in RoutingKeys.All)
            await PublishAsync(key, NextId(), $"Su kien {key}");
        break;
    case "dup":
        var id = NextId();
        await PublishAsync(RoutingKeys.OrderPaid, id, "Thanh toan don hang (lan 1)");
        await PublishAsync(RoutingKeys.OrderPaid, id, "Thanh toan don hang (lan 2 - TRUNG)");
        break;
    case "v2":
        await PublishAsync(RoutingKeys.OrderCreated, NextId(), "Don hang moi (co Priority)", true);
        break;
    default:
        for (var i = 0; i < count; i++)
            await PublishAsync(mode, NextId(), $"Su kien {mode} #{i + 1}");
        break;
}
return 0;

string NextId() => $"EVT-{StudentInfo.Last4}-{Guid.NewGuid().ToString("N")[..6]}";

async Task PublishAsync(string key, string id, string message, bool v2 = false)
{
    var evt = new DemoEvent(id, key, message, v2 ? "2.0" : "1.0", DateTimeOffset.UtcNow);
    var body = v2
        ? JsonSerializer.SerializeToUtf8Bytes(new { evt.EventId, evt.EventType, evt.Message, evt.Version, evt.Timestamp, Priority = "High" })
        : JsonSerializer.SerializeToUtf8Bytes(evt);
    var properties = new BasicProperties
    {
        ContentType = "application/json", MessageId = id, Type = key, Persistent = true
    };
    await channel.BasicPublishAsync(EventNames.Exchange, key, mandatory: false, properties, body);
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da phat {id} key={key} ({body.Length} byte)");
}
