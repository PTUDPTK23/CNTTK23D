using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var hostName = args.Length > 0 && !string.IsNullOrWhiteSpace(args[0])
    ? args[0]
    : "localhost";

var factory = new ConnectionFactory { HostName = hostName };

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.ExchangeDeclareAsync(
    exchange: EventNames.Exchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false);

Console.WriteLine($"[Publisher] Da ket noi toi RabbitMQ ({hostName}) - Exchange: {EventNames.Exchange} (topic)");

var menu = new (string Key, string RoutingKey, string DefaultMessage)[]
{
    ("1", RoutingKeys.OrderCreated,   "Don hang moi #1001 - Khach hang VIP"),
    ("2", RoutingKeys.OrderPaid,      "Don hang da thanh toan"),
    ("3", RoutingKeys.OrderShipped,   "Don hang da giao cho don vi van chuyen"),
    ("4", RoutingKeys.UserRegistered, "Nguoi dung moi da dang ky"),
    ("5", RoutingKeys.UserUpdated,    "Thong tin nguoi dung da cap nhat")
};

var counter = 0;

while (true)
{
    Console.WriteLine("\n=== CHON SU KIEN DE PHAT ===");
    foreach (var item in menu)
    {
        Console.WriteLine($"  {item.Key}. {item.RoutingKey} - {item.DefaultMessage}");
    }
    Console.Write("Nhap 1-5 (hoac 'exit' de thoat): ");
    var input = Console.ReadLine()?.Trim();

    if (string.Equals(input, "exit", StringComparison.OrdinalIgnoreCase))
        break;

    var selected = menu.FirstOrDefault(m => m.Key == input);
    if (selected.Key is null)
    {
        Console.WriteLine("[!] Lua chon khong hop le. Vui long nhap tu 1 den 5 hoac 'exit'.");
        continue;
    }

    counter++;
    var eventId = $"EVT-{counter:D4}";
    var evt = new DemoEvent(
        EventId: eventId,
        EventType: selected.RoutingKey,
        Message: selected.DefaultMessage,
        Version: "1.0",
        Timestamp: DateTimeOffset.UtcNow);

    var json = JsonSerializer.Serialize(evt);
    var body = Encoding.UTF8.GetBytes(json);

    var props = new BasicProperties
    {
        ContentType = "application/json",
        MessageId = evt.EventId,
        Type = evt.EventType,
        Persistent = true
    };

    await channel.BasicPublishAsync(
        exchange: EventNames.Exchange,
        routingKey: selected.RoutingKey,
        mandatory: false,
        basicProperties: props,
        body: body);

    Console.WriteLine($"[x] Da phat {evt.EventId} | routingKey={selected.RoutingKey}");
    Console.WriteLine($"    JSON: {json}");
}