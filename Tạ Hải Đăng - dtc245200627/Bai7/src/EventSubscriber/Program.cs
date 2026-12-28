using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var bindingPattern = args.Length > 0 ? args[0] : "order.*";
var queueName = $"demo.subscriber.{bindingPattern.Replace("*", "star").Replace("#", "hash")}";
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost",
    UserName = Environment.GetEnvironmentVariable("RABBITMQ_USER") ?? "guest",
    Password = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD") ?? "guest"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false, arguments: null);
var queue = await channel.QueueDeclareAsync(queue: queueName, durable: false, exclusive: true, autoDelete: true, arguments: null);
await channel.QueueBindAsync(queue.QueueName, EventNames.Exchange, bindingPattern, arguments: null);
Console.WriteLine($"{StudentInfo.Tag} Đang nghe queue '{queue.QueueName}', binding '{bindingPattern}'. Ctrl+C để dừng.");
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    try
    {
        var evt = JsonSerializer.Deserialize<DemoEvent>(Encoding.UTF8.GetString(ea.Body.Span));
        if (evt is null)
        {
            await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
            return;
        }
        Console.WriteLine($"{StudentInfo.Tag} Nhận: {evt.EventId} | {ea.RoutingKey} | v{evt.Version} | {evt.Message}");
        await Task.Delay(500);
        await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Lỗi xử lý: {ex.Message}");
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
    }
};
await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false);
await channel.BasicConsumeAsync(queue.QueueName, autoAck: false, consumer: consumer);
await Task.Delay(Timeout.InfiniteTimeSpan);
