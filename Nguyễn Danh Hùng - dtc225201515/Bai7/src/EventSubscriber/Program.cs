using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var pattern = args.FirstOrDefault() ?? "order.*";
var host = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost";
var factory = new ConnectionFactory { HostName = host, ClientProvidedName = $"EventSubscriber-{pattern}-{StudentInfo.Mssv}" };
using var connection = factory.CreateConnection(); using var channel = connection.CreateModel();
channel.ExchangeDeclare(EventNames.Exchange, ExchangeType.Topic, true, false);
var queue = $"demo.subscriber.{pattern.Replace("*", "star").Replace("#", "hash")}.{StudentInfo.Last4}";
channel.QueueDeclare(queue, false, true, true); channel.QueueBind(queue, EventNames.Exchange, pattern);
var processed = new ConcurrentDictionary<string, byte>();
var consumer = new EventingBasicConsumer(channel);
consumer.Received += (_, ea) =>
{
    var evt = JsonSerializer.Deserialize<DemoEvent>(Encoding.UTF8.GetString(ea.Body.ToArray()));
    if (evt is null) { channel.BasicNack(ea.DeliveryTag, false, false); return; }
    if (!processed.TryAdd(evt.EventId, 0)) Console.WriteLine($"{StudentInfo.Tag} Bỏ qua trùng lặp: {evt.EventId}");
    else Console.WriteLine($"{StudentInfo.Tag} Nhận {evt.EventId} [{ea.RoutingKey}] v{evt.Version} - {evt.Message}");
    channel.BasicAck(ea.DeliveryTag, false);
};
channel.BasicConsume(queue, false, consumer);
Console.WriteLine($"{StudentInfo.Tag} Subscriber pattern={pattern}, queue={queue}");
await Task.Delay(Timeout.InfiniteTimeSpan);
