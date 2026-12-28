using RabbitMQ.Client;

namespace Kttx2;

public record MealTicket(string TicketId, string GroupName, int MealCount);

public static class Kitchen
{
    public const string QueueName = "kitchen.orders";

    public static ConnectionFactory CreateFactory() => new()
    {
        HostName = "localhost",
        Port = int.Parse(Environment.GetEnvironmentVariable("RABBITMQ_PORT") ?? "5672")
    };

    // Cả hai chương trình đều có thể khởi động trước và khai báo cùng hàng đợi.
    public static Task<QueueDeclareOk> DeclareQueueAsync(IChannel channel,
        CancellationToken cancellationToken = default) =>
        channel.QueueDeclareAsync(queue: QueueName, durable: true, exclusive: false,
            autoDelete: false, arguments: null, cancellationToken: cancellationToken);
}
