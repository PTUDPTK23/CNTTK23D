using System.Text.Json;
using Kitchen.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

Console.OutputEncoding = System.Text.Encoding.UTF8;
using var stopping = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stopping.Cancel(); };
var factory = new ConnectionFactory { HostName = "localhost" };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
// Declare the queue here so the worker can start before the server.
await channel.QueueDeclareAsync("kitchen.orders", durable: true,
    exclusive: false, autoDelete: false, arguments: null);
await channel.BasicQosAsync(0, 1, false);
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    KitchenOrder? order;
    try
    {
        order = JsonSerializer.Deserialize<KitchenOrder>(ea.Body.Span);
    }
    catch (JsonException ex)
    {
        Console.Error.WriteLine($"Bo JSON sai cu phap: {ex.Message}");
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
        return;
    }
    if (order is null || string.IsNullOrWhiteSpace(order.TicketId)
        || string.IsNullOrWhiteSpace(order.GroupName) || order.MealCount < 1)
    {
        Console.Error.WriteLine("Bo phieu thieu du lieu hoac du lieu khong hop le.");
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
        return;
    }
    Console.WriteLine($"Chuan bi suat an: ma phieu={order.TicketId}, ten doan={order.GroupName}, so suat an={order.MealCount}");
    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
};
var consumerTag = await channel.BasicConsumeAsync("kitchen.orders", autoAck: false, consumer: consumer);
Console.WriteLine("Worker dang nghe kitchen.orders. Nhan Ctrl+C de dung.");
try { await Task.Delay(Timeout.Infinite, stopping.Token); }
catch (OperationCanceledException) when (stopping.IsCancellationRequested) { }
await channel.BasicCancelAsync(consumerTag);
