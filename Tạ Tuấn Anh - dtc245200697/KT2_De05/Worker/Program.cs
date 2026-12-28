using System.Text;
using System.Text.Json;
using Meals;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

Console.OutputEncoding = new System.Text.UTF8Encoding(false);

var factory = new ConnectionFactory { HostName = "localhost" };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(queue: Kitchen.Queue, durable: true, exclusive: false, autoDelete: false);
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    MealTicket? ticket;
    try
    {
        ticket = JsonSerializer.Deserialize<MealTicket>(delivery.Body.Span);
        if (ticket is null || string.IsNullOrWhiteSpace(ticket.TicketCode)
            || string.IsNullOrWhiteSpace(ticket.GroupName) || ticket.MealCount < 1)
            throw new JsonException("Nội dung phiếu không hợp lệ.");
    }
    catch (JsonException ex)
    {
        Console.WriteLine($"Từ chối JSON không hợp lệ: {ex.Message}");
        await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false);
        return;
    }

    Console.WriteLine($"Mã phiếu: {ticket.TicketCode} | Đoàn: {ticket.GroupName} | Số suất: {ticket.MealCount}");
    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
};
await channel.BasicConsumeAsync(queue: Kitchen.Queue, autoAck: false, consumer: consumer);
Console.WriteLine("Worker đang chờ phiếu. Nhấn Ctrl+C để dừng.");
var stop = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.TrySetResult(); };
await stop.Task;
