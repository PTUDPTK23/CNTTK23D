using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var factory = new ConnectionFactory
{
    HostName = "localhost"
};

await using var connection =
    await factory.CreateConnectionAsync();

await using var channel =
    await connection.CreateChannelAsync();

await channel.QueueDeclareAsync(
    queue: "kitchen.orders",
    durable: false,
    exclusive: false,
    autoDelete: false,
    arguments: null
);

var consumer = new AsyncEventingBasicConsumer(channel);

consumer.ReceivedAsync += async (sender, args) =>
{
    try
    {
        var ticket = JsonSerializer.Deserialize<MealTicket>(
            args.Body.Span,
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }
        );

        if (ticket == null ||
            string.IsNullOrWhiteSpace(ticket.TicketId) ||
            string.IsNullOrWhiteSpace(ticket.GroupName) ||
            ticket.MealCount < 1)
        {
            throw new JsonException("Phieu khong hop le");
        }

        Console.WriteLine(
            $"Ma phieu: {ticket.TicketId} | " +
            $"Doan: {ticket.GroupName} | " +
            $"So suat: {ticket.MealCount}"
        );

        await channel.BasicAckAsync(
            deliveryTag: args.DeliveryTag,
            multiple: false
        );
    }
    catch (JsonException)
    {
        Console.WriteLine("JSON loi - Tu choi phieu");

        await channel.BasicNackAsync(
            deliveryTag: args.DeliveryTag,
            multiple: false,
            requeue: false
        );
    }
};

await channel.BasicConsumeAsync(
    queue: "kitchen.orders",
    autoAck: false,
    consumer: consumer
);

Console.WriteLine("Worker dang cho phieu...");

await Task.Delay(Timeout.InfiniteTimeSpan);

public class MealTicket
{
    public string TicketId { get; set; } = "";
    public string GroupName { get; set; } = "";
    public int MealCount { get; set; }
}
