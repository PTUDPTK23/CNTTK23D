using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName")
    ?? "localhost";

var bindingPattern = args.Length > 0 ? args[0] : "order.*";

var factory = new ConnectionFactory
{
    HostName = hostName,
    ClientProvidedName =
        $"EventSubscriber-{bindingPattern}-{StudentInfo.Mssv}"
};

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

// Khai báo exchange
await channel.ExchangeDeclareAsync(
    exchange: EventNames.Exchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false,
    arguments: null);

// Tạo tên hàng đợi
var queueName = $"demo.subscriber.{bindingPattern.Replace("*", "star").Replace("#", "hash")}";

// Khai báo hàng đợi
await channel.QueueDeclareAsync(
    queue: queueName,
    durable: false,
    exclusive: true,
    autoDelete: true,
    arguments: null);

// Liên kết hàng đợi với exchange
await channel.QueueBindAsync(
    queue: queueName,
    exchange: EventNames.Exchange,
    routingKey: bindingPattern,
    arguments: null);

Console.WriteLine($"{StudentInfo.Tag} Subscriber dang lang nghe: exchange={EventNames.Exchange}, pattern={bindingPattern}");

Console.WriteLine($"{StudentInfo.Tag} Queue: {queueName}");

// Nhận tin
var consumer = new AsyncEventingBasicConsumer(channel);

consumer.ReceivedAsync += async (_, eventArgs) =>
{
    var json = Encoding.UTF8.GetString(eventArgs.Body.Span);

    var evt = JsonSerializer.Deserialize<DemoEvent>(json);

    if (evt is null)
    {
        await channel.BasicNackAsync(
            eventArgs.DeliveryTag,
            multiple: false,
            requeue: false);

        return;
    }

    Console.WriteLine(
        $"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Nhan: {evt.EventId} [{eventArgs.RoutingKey}] v{evt.Version} - {evt.Message}");

    // Giả lập thời gian xử lý
    await Task.Delay(TimeSpan.FromMilliseconds(500));

    // Xác nhận đã xử lý thành công
    await channel.BasicAckAsync(
        eventArgs.DeliveryTag,
        multiple: false);
};

await channel.BasicConsumeAsync(
    queue: queueName,
    autoAck: false,
    consumer: consumer);

Console.WriteLine($"{StudentInfo.Tag} Nhan Ctrl+C de dung.");

await Task.Delay(Timeout.InfiniteTimeSpan);