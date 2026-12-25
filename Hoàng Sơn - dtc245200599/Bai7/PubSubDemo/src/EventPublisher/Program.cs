using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var factory = new ConnectionFactory {
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"EventPublisher-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);
var mode = args.FirstOrDefault();
string[] keys = mode switch {
    "--dup" => ["order.created", "order.created"],
    "v2" => ["order.created.v2"],
    null => RoutingKeys.All,
    _ => Enumerable.Repeat(mode, args.Length > 1 ? int.Parse(args[1]) : 1).ToArray()
};
var duplicateId = $"EVT-{StudentInfo.Last4}-{Guid.NewGuid():N}";
foreach (var key in keys) {
    var id = mode == "--dup" ? duplicateId : $"EVT-{StudentInfo.Last4}-{Guid.NewGuid():N}";
    var evt = new DemoEvent(id, key, $"Event {key}", mode == "v2" ? "2" : "1", DateTimeOffset.UtcNow);
    await channel.BasicPublishAsync(EventNames.Exchange, key, false, new BasicProperties { ContentType = "application/json", MessageId = id, Persistent = true }, Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evt)));
    Console.WriteLine($"{StudentInfo.Tag} Phat: {id} [{key}] v{evt.Version}");
}