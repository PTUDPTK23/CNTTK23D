using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var mode = args.FirstOrDefault() ?? "all";
var count = args.Length > 1 && int.TryParse(args[1], out var n) ? Math.Clamp(n, 1, 100) : 1;
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"EventPublisher-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);

string NextId() => $"EVT-{StudentInfo.Last4}-{Guid.NewGuid().ToString("N")[..6]}";

async Task SendAsync(string key, string id, string message, string version = "1.0", bool extra = false)
{
    var evt = new DemoEvent(id, key, message, version, DateTimeOffset.UtcNow);
    var json = extra
        ? JsonSerializer.Serialize(new { evt.EventId, evt.EventType, evt.Message, evt.Version, evt.Timestamp, Priority = "High" })
        : JsonSerializer.Serialize(evt);
    var body = Encoding.UTF8.GetBytes(json);
    var properties = new BasicProperties
    {
        ContentType = "application/json", MessageId = id, Type = key, Persistent = true
    };
    await channel.BasicPublishAsync(EventNames.Exchange, key, false, properties, body);
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da phat {id} key={key} ({body.Length} byte)");
}

switch (mode)
{
    case "all":
        foreach (var key in RoutingKeys.All) await SendAsync(key, NextId(), $"Su kien {key}");
        break;
    case "dup":
        var id = NextId();
        await SendAsync(RoutingKeys.OrderPaid, id, "Thanh toan don hang lan 1");
        await SendAsync(RoutingKeys.OrderPaid, id, "Thanh toan don hang lan 2");
        break;
    case "v2":
        await SendAsync(RoutingKeys.OrderCreated, NextId(), "Don hang phien ban 2", "2.0", true);
        break;
    default:
        for (var i = 0; i < count; i++) await SendAsync(mode, NextId(), $"Su kien {mode} #{i + 1}");
        break;
}
Console.WriteLine($"{StudentInfo.Tag} Xong. Publisher khong biet ai da nhan.");

