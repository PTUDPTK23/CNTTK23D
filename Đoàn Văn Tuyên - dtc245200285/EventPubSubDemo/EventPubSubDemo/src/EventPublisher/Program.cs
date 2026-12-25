using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var hostName = Environment.GetEnvironmentVariable("RabbitMQ_HostName") ?? "localhost";
var key = args.Length > 0 ? args[0] : RoutingKeys.OrderCreated;
var message = args.Length > 1 ? args[1] : "Don hang moi duoc tao";
var eventId = args.Length > 2 ? args[2] : Guid.NewGuid().ToString("N");
var version = args.Length > 3 ? args[3] : "1.0";

var factory = new ConnectionFactory { HostName = hostName };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.ExchangeDeclareAsync(
    exchange: EventNames.Exchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false,
    arguments: null);

var evt = new DemoEvent(
    EventId: eventId,
    EventType: key,
    Message: message,
    Version: version,
    Timestamp: DateTimeOffset.UtcNow);

var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evt));
var properties = new BasicProperties
{
    ContentType = "application/json",
    MessageId = evt.EventId,
    Type = evt.EventType,
    Persistent = true
};

await channel.BasicPublishAsync(
    exchange: EventNames.Exchange,
    routingKey: key,
    mandatory: false,
    basicProperties: properties,
    body: body);

Console.WriteLine($"Da goi publish: {evt.EventId} [{key}] v{version}");
