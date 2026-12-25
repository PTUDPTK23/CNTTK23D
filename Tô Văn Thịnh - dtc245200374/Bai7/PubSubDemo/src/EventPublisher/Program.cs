using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

var factory = new ConnectionFactory
{
    HostName = "localhost",
    UserName = "guest",
    Password = "guest",
    ClientProvidedName = $"EventPublisher-{StudentInfo.Mssv}"
};

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.ExchangeDeclareAsync(
    exchange: EventNames.Exchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false,
    arguments: null);

var duplicateMode = args.Length > 0 &&
    string.Equals(args[0], "dup", StringComparison.OrdinalIgnoreCase);

(string RoutingKey, string Message)[] events;

if (duplicateMode)
{
    events = new[]
    {
        (RoutingKeys.OrderPaid, "Thanh toán đơn hàng")
    };
}
else if (args.Length > 0)
{
    var routingKey = args[0];
    events = new[]
    {
        (routingKey, $"Sự kiện {routingKey}")
    };
}
else
{
    events = new (string RoutingKey, string Message)[]
    {
        (RoutingKeys.OrderCreated, "Đơn hàng được tạo"),
        (RoutingKeys.OrderPaid, "Đơn hàng đã thanh toán"),
        (RoutingKeys.OrderShipped, "Đơn hàng đã giao"),
        (RoutingKeys.UserRegistered, "Người dùng mới đăng ký"),
        (RoutingKeys.UserUpdated, "Thông tin người dùng được cập nhật")
    };
}

foreach (var item in events)
{
    // Trong chế độ dup, hai lần gửi dùng chung một EventId và cùng nội dung.
    var suffix = Guid.NewGuid().ToString("N")[..6];
    var evt = new DemoEvent(
        EventId: $"EVT-{StudentInfo.Last4}-{suffix}",
        EventType: item.RoutingKey,
        Message: item.Message,
        Version: "1.0",
        Timestamp: DateTimeOffset.UtcNow);

    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evt));
    var properties = new BasicProperties
    {
        ContentType = "application/json",
        MessageId = evt.EventId,
        Type = evt.EventType,
        DeliveryMode = DeliveryModes.Persistent
    };

    var repeatCount = duplicateMode ? 2 : 1;
    for (var copy = 1; copy <= repeatCount; copy++)
    {
        await channel.BasicPublishAsync(
            exchange: EventNames.Exchange,
            routingKey: item.RoutingKey,
            mandatory: false,
            basicProperties: properties,
            body: body);

        Console.WriteLine(
            $"{StudentInfo.Tag} Đã phát {evt.EventId} key={item.RoutingKey}" +
            (duplicateMode ? $" bản {copy}/2" : $" ({body.Length} byte)"));
    }
}
