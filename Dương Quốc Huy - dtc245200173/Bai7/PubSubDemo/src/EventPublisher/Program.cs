using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var mode = args.FirstOrDefault() ?? "all";
var count = args.Length == 2 ? int.Parse(args[1]) : 1;
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"EventPublisher-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true, true));
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);

string NextId() => $"EVT-{StudentInfo.Last4}-{Guid.NewGuid():N}"[..15];

async Task Publish(string key, string id, string message, bool v2 = false)
{
    var evt = new DemoEvent(id, key, message, v2 ? "2.0" : "1.0", DateTimeOffset.UtcNow);
    var body = v2
        ? JsonSerializer.SerializeToUtf8Bytes(new { evt.EventId, evt.EventType, evt.Message, evt.Version, evt.Timestamp, Priority = "High" })
        : JsonSerializer.SerializeToUtf8Bytes(evt);
    var props = new BasicProperties { Persistent = true, MessageId = id, Type = key, ContentType = "application/json" };
    await channel.BasicPublishAsync(EventNames.Exchange, key, mandatory: false, basicProperties: props, body: body);
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da phat {id} key={key}");
}

switch (mode)
{
    case "all":
        foreach (var key in RoutingKeys.All)
            await Publish(key, NextId(), $"Su kien {key}");
        break;
    case "dup":
        var id = NextId();
        await Publish("order.paid", id, "Thanh toan lan 1");
        await Publish("order.paid", id, "Thanh toan lan 2");
        break;
    case "v2":
        await Publish("order.created", NextId(), "Don hang moi", v2: true);
        break;
    default:
        for (var i = 0; i < count; i++)
            await Publish(mode, NextId(), $"Su kien {mode}");
        break;
}
