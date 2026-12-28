using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

const string queueName = "kitchen.orders";
var factory = new ConnectionFactory { HostName = "localhost" };

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(
    queue: queueName,
    durable: false,
    exclusive: false,
    autoDelete: false,
    arguments: null);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += (_, eventArgs) =>
{
    try
    {
        var json = Encoding.UTF8.GetString(eventArgs.Body.Span);
        var ticket = JsonSerializer.Deserialize<MealTicket>(json);
        if (ticket is null)
        {
            Console.Error.WriteLine("Không đọc được phiếu: nội dung JSON rỗng.");
            return Task.CompletedTask;
        }

        Console.WriteLine($"Mã phiếu: {ticket.TicketId} | Tên đoàn: {ticket.GroupName} | Số suất ăn: {ticket.MealCount}");
    }
    catch (JsonException exception)
    {
        Console.Error.WriteLine($"Phiếu JSON không hợp lệ: {exception.Message}");
    }

    return Task.CompletedTask;
};

await channel.BasicConsumeAsync(queue: queueName, autoAck: true, consumer: consumer);
Console.WriteLine($"Worker đang chờ phiếu trên hàng đợi {queueName}...");
await Task.Delay(Timeout.InfiniteTimeSpan);

sealed record MealTicket(string TicketId, string GroupName, int MealCount);
