using Bai7.Common;
using EventContracts;

var mode = args.FirstOrDefault();
var count = 1;
if (args.Length > 2 || (args.Length == 2 &&
    (mode is "dup" or "v2" || !int.TryParse(args[1], out count) || count < 1)))
{
    Console.Error.WriteLine("Cach dung: EventPublisher [dup | v2 | <routing key> [so luong]]");
    return 2;
}

await using var connection = await Broker.ConnectAsync("EventPublisher");
await using var channel = await Broker.OpenPublisherAsync(connection);
await Broker.DeclareTopicAsync(channel, EventNames.Exchange);

switch (mode)
{
    case null:
        foreach (var key in EventNames.DefaultKeys)
            await SendAsync(key, NewEvent(key));
        break;
    case "dup":
        var duplicate = NewEvent("order.paid");
        await SendAsync(duplicate.EventType, duplicate);
        await SendAsync(duplicate.EventType, duplicate);
        break;
    case "v2":
        var original = NewEvent("order.created");
        await Broker.PublishAsync(channel, EventNames.Exchange, original.EventType, original.EventId, new
        {
            original.EventId, original.EventType, original.Message, Version = "2.0", original.OccurredAt, Priority = "High"
        });
        Console.WriteLine($"{StudentInfo.Tag} Da phat {original.EventId} key={original.EventType} v2.0");
        break;
    default:
        for (var i = 0; i < count; i++)
            await SendAsync(mode, NewEvent(mode));
        break;
}

return 0;

static DemoEvent NewEvent(string key) =>
    new($"EVT-{StudentInfo.Last4}-{Guid.NewGuid().ToString("N")[..6]}", key, $"Su kien {key}", "1.0", DateTimeOffset.UtcNow);

async Task SendAsync(string key, DemoEvent evt)
{
    await Broker.PublishAsync(channel, EventNames.Exchange, key, evt.EventId, evt);
    Console.WriteLine($"{StudentInfo.Tag} Da phat {evt.EventId} key={key} v{evt.Version}");
}
