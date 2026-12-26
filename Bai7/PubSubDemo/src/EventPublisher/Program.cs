using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var hostName = Environment.GetEnvironmentVariable("RabbitMQ_HostName") ?? "localhost";
var mode = args.Length > 0 ? args[0] : "all";
var count = args.Length > 1 && int.TryParse(args[1], out var n) ? Math.Clamp(n, 1, 100) : 1;
var factory = new ConnectionFactory { HostName = hostName, ClientProvidedName = $"EventPublisher-{StudentInfo.Mssv}" };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);
string NextId() => $"EVT-{StudentInfo.Last4}-{Guid.NewGuid():N}"[..18];

switch (mode)
{
    case "all":
        foreach (var key in RoutingKeys.All) await PublishAsync(key, NextId(), $"Su kien {key}", "1.0");
        break;
    case "dup":
        var duplicateId = NextId();
        await PublishAsync(RoutingKeys.OrderPaid, duplicateId, "Thanh toan don hang lan 1", "1.0");
        await PublishAsync(RoutingKeys.OrderPaid, duplicateId, "Thanh toan don hang lan 2 - trung", "1.0");
        break;
    case "v2":
        await PublishAsync("order.created", NextId(), "Don hang moi phien ban 2.0 co Priority", "2.0", "High");
        break;
    default:
        for (var i = 1; i <= count; i++) await PublishAsync(mode, NextId(), $"Su kien {mode} #{i}", "1.0");
        break;
}
Console.WriteLine($"{StudentInfo.Tag} Xong. Publisher khong biet ai da nhan.");

async Task PublishAsync(string key, string id, string message, string version, string? priority = null)
{
    var json = priority is null
        ? JsonSerializer.Serialize(new DemoEvent(id, key, message, version, DateTimeOffset.UtcNow))
        : JsonSerializer.Serialize(new { EventId = id, EventType = key, Message = message, Version = version, Timestamp = DateTimeOffset.UtcNow, Priority = priority });
    var body = Encoding.UTF8.GetBytes(json);
    var properties = new BasicProperties { ContentType = "application/json", MessageId = id, Type = key, Persistent = true };
    await channel.BasicPublishAsync(EventNames.Exchange, key, mandatory: false, basicProperties: properties, body: body);
    Console.WriteLine($"{StudentInfo.Tag} Da phat {id} key={key} ({body.Length} byte)");
}
