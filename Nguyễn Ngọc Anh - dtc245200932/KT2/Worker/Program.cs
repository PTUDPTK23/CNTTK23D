using System.Text;
using System.Text.Json;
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

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (model, ea) =>
{
    string json = Encoding.UTF8.GetString(ea.Body.ToArray());
    try
    {
        var order = JsonSerializer.Deserialize<OrderMessage>(json);
        if (order == null || string.IsNullOrWhiteSpace(order.TicketId))
        {
            throw new JsonException("Thieu thong tin phieu.");
        }

        Console.WriteLine($"Ma phieu: {order.TicketId} | Ten doan: {order.GroupName} | So suat an: {order.MealCount}");

        await channel.BasicAckAsync(deliveryTag: ea.DeliveryTag, multiple: false);
    }
    catch (JsonException)
    {
        Console.WriteLine($"[LOI JSON] Tu choi thong diep loi: {json}");
        await channel.BasicNackAsync(deliveryTag: ea.DeliveryTag, multiple: false, requeue: false);
    }
};

await channel.BasicConsumeAsync(
    queue: QueueName,
    autoAck: false,
    consumer: consumer);

Console.WriteLine("Worker dang lang nghe tren 'kitchen.orders'... Nhan Enter de dung.");
Console.ReadLine();

record OrderMessage(string TicketId, string GroupName, int MealCount);
