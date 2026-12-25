using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var mode = args.FirstOrDefault() ?? "all";
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "127.0.0.1",
    ClientProvidedName = $"EventPublisher-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync(
    new CreateChannelOptions(true, true));
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true);
var keys = mode switch
{
    "all" => EventNames.Keys,
    "dup" => ["order.created", "order.created"],
    "v2" => ["order.created"],
    _ => Enumerable.Repeat(mode, args.Length > 1 && int.TryParse(args[1], out int count)
        ? Math.Clamp(count, 1, 100) : 1).ToArray()
};
string NextId() => $"EVT-{StudentInfo.Last4}-{Guid.NewGuid().ToString("N")[..8]}";
var duplicateId = NextId();
foreach (var key in keys)
{
    var id = mode == "dup" ? duplicateId : NextId();
    var message = $"Su kien {key}";
    var body = mode == "v2"
        ? JsonSerializer.SerializeToUtf8Bytes(new { EventId = id, Message = message, Version = "2.0", Priority = 1 })
        : JsonSerializer.SerializeToUtf8Bytes(new DemoEvent(id, message, "1.0"));
    await channel.BasicPublishAsync(EventNames.Exchange, key, false, body);
    Console.WriteLine($"{StudentInfo.Tag} Da phat {id} [{key}]");
}
