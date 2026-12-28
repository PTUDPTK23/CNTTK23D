
using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var factory = new ConnectionFactory
{
    HostName = "localhost",
    UserName = "guest",
    Password = "guest"
};

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.ExchangeDeclareAsync(
    exchange: EventNames.Exchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false,
    arguments: null);

if (args.Length > 0 && args[0] == "dup")
{
    var eventId = $"{StudentInfo.Mssv}-9942b4";

    for (int i = 1; i <= 2; i++)
    {
        var demoEvent = new DemoEvent(
            EventId: eventId,
            EventType: "order.paid",
            Message: $"Thanh toan don hang (lan {i})",
            Version: "1.0",
            Timestamp: DateTimeOffset.UtcNow);

        var message = JsonSerializer.Serialize(demoEvent);
        var body = Encoding.UTF8.GetBytes(message);

        await channel.BasicPublishAsync(
            exchange: EventNames.Exchange,
            routingKey: "order.paid",
            body: body);

        Console.WriteLine(
            $"{StudentInfo.Tag} Da phat {eventId} key=order.paid");
    }
}
else
{
    var routingKey = RoutingKeys.OrderCreated;

    var demoEvent = new DemoEvent(
        EventId: Guid.NewGuid().ToString(),
        EventType: routingKey,
        Message: "Đơn hàng mới được tạo",
        Version: "1.0",
        Timestamp: DateTimeOffset.UtcNow);

    var message = JsonSerializer.Serialize(demoEvent);
    var body = Encoding.UTF8.GetBytes(message);

    await channel.BasicPublishAsync(
        exchange: EventNames.Exchange,
        routingKey: routingKey,
        body: body);

    Console.WriteLine(
        $"{StudentInfo.Tag} Publisher đã gửi sự kiện: {routingKey}");
    Console.WriteLine(message);
}
