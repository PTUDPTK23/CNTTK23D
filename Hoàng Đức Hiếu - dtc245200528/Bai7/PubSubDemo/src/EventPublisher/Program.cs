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

foreach (var key in RoutingKeys.All)
    await PublishAsync(key, NextId(), $"Su kien {key}");

async Task PublishAsync(string key, string id, string message, bool v2 = false)
{
    var evt = new DemoEvent(id, key, message, v2 ? "2.0" : "1.0", DateTimeOffset.UtcNow);
    var body = v2
        ? JsonSerializer.SerializeToUtf8Bytes(new { evt.EventId, evt.EventType, evt.Message, evt.Version, evt.Timestamp, Priority = 3 })
        : JsonSerializer.SerializeToUtf8Bytes(evt);
    var props = new BasicProperties { ContentType = "application/json", MessageId = id, Type = key };
    await channel.BasicPublishAsync(EventNames.Exchange, key, false, props, body);
    Console.WriteLine($"{StudentInfo.Tag} Gui {id} [{key}] v{evt.Version} - {message}");
}
