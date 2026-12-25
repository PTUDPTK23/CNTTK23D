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

var mode = args.FirstOrDefault() ?? "all";
switch (mode)
{
    case "all":
        foreach (var key in RoutingKeys.All)
            await PublishAsync(key, StudentInfo.NextId(), $"Su kien {key}");
        break;

    case "dup":
        var id = StudentInfo.NextId();
        await PublishAsync(RoutingKeys.OrderPaid, id, "Thanh toan don hang");
        await PublishAsync(RoutingKeys.OrderPaid, id, "Thanh toan don hang");
        break;

    case "v2":
        var v2Id = StudentInfo.NextId();
        await SendAsync(RoutingKeys.OrderCreated, v2Id, new
        {
            EventId = v2Id, EventType = RoutingKeys.OrderCreated,
            Message = "Don hang moi", Version = "2.0",
            Timestamp = DateTimeOffset.UtcNow, Priority = "High"
        });
        break;

    default:
        if (!int.TryParse(args.ElementAtOrDefault(1) ?? "1", out var count) || count < 1)
        {
            Console.Error.WriteLine("So luong phai la so nguyen duong.");
            Environment.ExitCode = 1;
            return;
        }
        for (var i = 1; i <= count; i++)
            await PublishAsync(mode, StudentInfo.NextId(), $"Su kien {mode} #{i}");
        break;
}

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
