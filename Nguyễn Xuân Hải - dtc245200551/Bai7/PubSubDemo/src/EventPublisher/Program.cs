using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var mode = args.Length > 0 ? args[0] : "all";
var count = args.Length > 1 && int.TryParse(args[1], out var n) ? n : 1;
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"EventPublisher-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);
Console.WriteLine($"{StudentInfo.Tag} Publisher: {EventNames.Exchange} (topic), mode={mode}");
string NextId() => $"EVT-{StudentInfo.Last4}-{Guid.NewGuid().ToString("N")[..6]}";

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
        var evt = new
        {
            EventId = NextId(), EventType = RoutingKeys.OrderCreated,
            Message = "Don hang moi (phien ban 2.0, co Priority)",
            Version = "2.0", Timestamp = DateTimeOffset.UtcNow, Priority = "High"
        };
        await SendAsync(evt.EventType, evt.EventId, JsonSerializer.Serialize(evt));
        break;
    default:
        for (var i = 0; i < count; i++)
            await PublishAsync(mode, NextId(), $"Su kien {mode} #{i + 1}");
        break;
}
Console.WriteLine($"{StudentInfo.Tag} Xong. Publisher khong biet ai da nhan.");

Task PublishAsync(string key, string id, string message) =>
    SendAsync(key, id, JsonSerializer.Serialize(new DemoEvent(id, key, message, "1.0", DateTimeOffset.UtcNow)));

async Task SendAsync(string key, string id, string json)
{
    var body = Encoding.UTF8.GetBytes(json);
    var properties = new BasicProperties
    {
        ContentType = "application/json", MessageId = id, Type = key, Persistent = true
    };
    await channel.BasicPublishAsync(exchange: EventNames.Exchange, routingKey: key,
        mandatory: false, basicProperties: properties, body: body);
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da phat {id} key={key}");
}
