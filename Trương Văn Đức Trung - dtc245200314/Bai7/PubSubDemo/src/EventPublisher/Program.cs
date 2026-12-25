using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using static EventContracts.StudentInfo;

var mode = args.FirstOrDefault() ?? "all";
int count = 1;
if (args.Length > 1 && (!int.TryParse(args[1], out count) || count < 1))
{
    Log("So lan phat phai la so nguyen duong.");
    return 2;
}
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"EventPublisher-{Mssv}"
};
try
{
    await using var connection = await factory.CreateConnectionAsync();
    await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true, true));
    await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, true, false);
    Log($"Phat {mode} -> {EventNames.Exchange}");
    string NextId() => $"EVT-{Last4}-{Guid.NewGuid().ToString("N")[..6]}";

    async Task SendAsync(string key, string id, string message, bool extended = false)
    {
        var ev = new DemoEvent(id, key, message, extended ? "2.0" : "1.0", DateTimeOffset.UtcNow);
        var body = extended
            ? JsonSerializer.SerializeToUtf8Bytes(new
              { ev.EventId, ev.EventType, ev.Message, ev.Version, ev.Timestamp, Priority = "High" })
            : JsonSerializer.SerializeToUtf8Bytes(ev);
        var props = new BasicProperties
        {
            MessageId = id, Type = key, ContentType = "application/json", Persistent = true
        };
        await channel.BasicPublishAsync(EventNames.Exchange, key, false, props, body);
        Log($"Gui {key} {id} v{ev.Version}");
    }

    switch (mode)
    {
        case "all":
            foreach (string key in RoutingKeys.All) await SendAsync(key, NextId(), $"Su kien {key}");
            break;
        case "dup":
            var id = NextId();
            await SendAsync(RoutingKeys.OrderPaid, id, "Thanh toan don hang");
            await SendAsync(RoutingKeys.OrderPaid, id, "Thanh toan don hang");
            break;
        case "v2":
            await SendAsync(RoutingKeys.OrderCreated, NextId(), "Don hang moi", true);
            break;
        default:
            for (var i = 1; i <= count; i++) await SendAsync(mode, NextId(), $"{mode} #{i}");
            break;
    }
    return 0;
}
catch (OperationInterruptedException ex)
{
    Log($"RabbitMQ {ex.ShutdownReason?.ReplyCode}: {ex.ShutdownReason?.ReplyText}");
    return 1;
}
catch (Exception ex) when (ex is RabbitMQClientException or IOException)
{
    Log($"{ex.GetType().Name}: {ex.Message}");
    return 1;
}
