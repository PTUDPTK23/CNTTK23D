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
    await PublishAsync(RoutingKeys.OrderPaid, id, "Thanh toan don hang (lan 1)", "1.0");
    await PublishAsync(RoutingKeys.OrderPaid, id, "Thanh toan don hang (lan 2 - TRUNG)", "1.0");
}
else if (mode == "v2")
    await PublishV2Async(RoutingKeys.OrderCreated, NextId());
else if (mode == "all")
    foreach (var key in RoutingKeys.All) await PublishAsync(key, NextId(), $"Su kien {key}", "1.0");
else
{
    var key = mode;
    var count = args.Length > 1 && int.TryParse(args[1], out var n) ? n : 1;
    for (var i = 0; i < count; i++) await PublishAsync(key, NextId(), $"Su kien {key}", "1.0");
}
Console.WriteLine($"{StudentInfo.Tag} Xong. Publisher khong biet ai da nhan - do la viec cua exchange.");

string NextId() => $"EVT-{StudentInfo.Last4}-{Guid.NewGuid().ToString("N")[..6]}";
async Task PublishV2Async(string key, string id)
{
    var json = JsonSerializer.Serialize(new { EventId = id, EventType = key, Message = "Don hang moi (phien ban 2.0, co Priority)", Version = "2.0", Timestamp = DateTimeOffset.UtcNow, Priority = "High" });
    await SendAsync(key, id, key, json);
}
async Task PublishAsync(string key, string id, string message, string version)
{
    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new DemoEvent(id, key, message, version, DateTimeOffset.UtcNow)));
    await SendAsync(key, id, key, Encoding.UTF8.GetString(body));
}
async Task SendAsync(string key, string id, string type, string json)
{
    var body = Encoding.UTF8.GetBytes(json);
    var properties = new BasicProperties { ContentType = "application/json", MessageId = id, Type = type, Persistent = true };
    await channel.BasicPublishAsync(EventNames.Exchange, key, mandatory: false, basicProperties: properties, body: body);
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da phat {id} key={key} ({body.Length} byte)");
}
