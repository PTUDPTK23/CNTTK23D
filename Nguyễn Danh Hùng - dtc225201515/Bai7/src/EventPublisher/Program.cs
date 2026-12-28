using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var mode = args.FirstOrDefault() ?? "all";
var host = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost";
var factory = new ConnectionFactory { HostName = host, ClientProvidedName = $"EventPublisher-{StudentInfo.Mssv}" };
using var connection = factory.CreateConnection();
using var channel = connection.CreateModel();
channel.ExchangeDeclare(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);
Console.WriteLine($"{StudentInfo.Tag} EventPublisher exchange={EventNames.Exchange}");
var keys = mode switch { "v2" => new[] { "order.created.v2" }, "dup" => new[] { "order.created", "order.created" }, _ => new[] { "order.created", "order.paid", "order.shipped", "user.registered", "user.updated" } };
var i = 0;
foreach (var key in keys)
{
    var evt = new DemoEvent($"EVT-{StudentInfo.Last4}-{++i:00}", key, $"Sự kiện {key}", mode == "v2" ? "2.0" : "1.0", DateTimeOffset.UtcNow);
    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evt));
    var props = channel.CreateBasicProperties(); props.Persistent = true; props.MessageId = evt.EventId; props.Type = nameof(DemoEvent);
    channel.BasicPublish(EventNames.Exchange, key, false, props, body);
    Console.WriteLine($"{StudentInfo.Tag} Phát {evt.EventId} [{key}] v{evt.Version}");
}
