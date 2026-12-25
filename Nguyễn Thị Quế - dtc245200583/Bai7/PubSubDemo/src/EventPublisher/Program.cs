using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
var factory = new ConnectionFactory { HostName = hostName, ClientProvidedName = $"EventPublisher-{StudentInfo.Mssv}" };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);

var mode = args.Length > 0 ? args[0] : "all";
if (mode == "dup")
{
    var id = NextId();
    await PublishAsync(RoutingKeys.OrderCreated, id, "Su kien order.created (gui lap)", "1.0");
    await PublishAsync(RoutingKeys.OrderCreated, id, "Su kien order.created (gui lap)", "1.0");
}
else if (mode == "v2")
    await PublishAsync(RoutingKeys.OrderCreated, NextId(), "Su kien order.created v2", "2.0");
else if (mode == "all")
    foreach (var key in RoutingKeys.All) await PublishAsync(key, NextId(), $"Su kien {key}", "1.0");
else
{
    var key = mode;
    var count = args.Length > 1 && int.TryParse(args[1], out var n) ? n : 1;
    for (var i = 0; i < count; i++) await PublishAsync(key, NextId(), $"Su kien {key}", "1.0");
}
Console.WriteLine($"{StudentInfo.Tag} Xong. Publisher khong biet ai da nhan - do la viec cua exchange.");

string NextId() => $"EVT-{StudentInfo.Last4}-{Guid.NewGuid():N}"[..^26];
async Task PublishAsync(string key, string id, string message, string version)
{
    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new DemoEvent(id, key, message, version, DateTimeOffset.UtcNow)));
    var properties = new BasicProperties { ContentType = "application/json", MessageId = id, Type = key, Persistent = true };
    await channel.BasicPublishAsync(EventNames.Exchange, key, mandatory: false, basicProperties: properties, body: body);
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da phat {id} key={key} ({body.Length} byte)");
}
