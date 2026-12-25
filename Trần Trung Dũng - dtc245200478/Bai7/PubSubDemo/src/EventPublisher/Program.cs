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
Console.WriteLine($"{StudentInfo.Tag} Exchange: {EventNames.Exchange} (topic)");

foreach (var key in RoutingKeys.All)
    await PublishAsync(key, StudentInfo.NextId(), $"Su kien {key}");

async Task SendAsync(string key, string id, object message)
{
    var body = JsonSerializer.SerializeToUtf8Bytes(message);
    var properties = new BasicProperties
    {
        MessageId = id, ContentType = "application/json", Type = key, Persistent = true
    };
    await channel.BasicPublishAsync(EventNames.Exchange, key, mandatory: false,
        basicProperties: properties, body: body);
    Console.WriteLine($"{StudentInfo.Tag} {DateTime.Now:HH:mm:ss} Da phat {id} {key} ({body.Length} byte)");
}

Task PublishAsync(string key, string id, string message) =>
    SendAsync(key, id, new DemoEvent(id, key, message, "1.0", DateTimeOffset.UtcNow));
