using System.Text;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

const string QueueName = "kitchen.orders";

var factory = new ConnectionFactory { HostName = "localhost" };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.QueueDeclareAsync(
    queue: QueueName,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

Console.WriteLine($"[*] Worker dang cho phieu tren '{QueueName}'... Nhan Ctrl+C de thoat.");

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (model, ea) =>
{
    var json = Encoding.UTF8.GetString(ea.Body.ToArray());
    Console.WriteLine($"[NHAN DUOC] {json}");
    await Task.CompletedTask;
};

await channel.BasicConsumeAsync(queue: QueueName, autoAck: true, consumer: consumer);

Console.ReadLine();