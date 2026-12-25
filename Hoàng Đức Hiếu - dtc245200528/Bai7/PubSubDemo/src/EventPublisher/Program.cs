using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"EventPublisher-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);
string NextId() => $"EVT-{StudentInfo.Last4}-{Guid.NewGuid().ToString("N")[..6]}";

var mode = args.FirstOrDefault() ?? "all";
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
        await PublishAsync(RoutingKeys.OrderCreated, NextId(), "Don hang moi (phien ban 2.0, co Priority)", true);
        break;
    default:
        var count = args.Length > 1 && int.TryParse(args[1], out var n) ? n : 1;
        for (var i = 1; i <= count; i++)
            await PublishAsync(mode, NextId(), $"Su kien {mode} #{i}");
        break;
}

Console.WriteLine($"{StudentInfo.Tag} Xong. Publisher khong biet ai da nhan - do la viec cua exchange.");

async Task PublishAsync(string key, string id, string message, bool v2 = false)
{
    var evt = new DemoEvent(id, key, message, v2 ? "2.0" : "1.0", DateTimeOffset.UtcNow);
    var body = v2
        ? JsonSerializer.SerializeToUtf8Bytes(new { evt.EventId, evt.EventType, evt.Message, evt.Version, evt.Timestamp, Priority = "High" })
        : JsonSerializer.SerializeToUtf8Bytes(evt);
    var props = new BasicProperties { ContentType = "application/json", MessageId = id, Type = key, Persistent = true };
    await channel.BasicPublishAsync(EventNames.Exchange, key, false, props, body);
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da phat {id} key={key} ({body.Length} byte)");
}