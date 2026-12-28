using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var routingKey = args.Length > 0 ? args[0] : RoutingKeys.OrderCreated;
var allowedKeys = new[] { RoutingKeys.OrderCreated, RoutingKeys.OrderPaid, RoutingKeys.OrderShipped, RoutingKeys.UserRegistered, RoutingKeys.UserUpdated };
if (!allowedKeys.Contains(routingKey, StringComparer.Ordinal))
{
    Console.Error.WriteLine($"Routing key không hợp lệ. Dùng: {string.Join(", ", allowedKeys)}");
    return 2;
}
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost",
    UserName = Environment.GetEnvironmentVariable("RABBITMQ_USER") ?? "guest",
    Password = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD") ?? "guest"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false, arguments: null);
var evt = new DemoEvent($"EVT-{StudentInfo.Last4}-{Guid.NewGuid():N}"[..19], routingKey, "Đơn hàng mới được tạo", "1.0", DateTimeOffset.UtcNow);
var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evt));
var properties = new BasicProperties { ContentType = "application/json", MessageId = evt.EventId, Type = evt.EventType, Persistent = true };
await channel.BasicPublishAsync(EventNames.Exchange, routingKey, mandatory: false, basicProperties: properties, body: body);
Console.WriteLine($"{StudentInfo.Tag} Đã publish {evt.EventId} | {routingKey} | {evt.Message}");
return 0;
