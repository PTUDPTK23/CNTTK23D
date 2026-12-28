using RabbitMQ.Client;

namespace Conference;

public sealed record TicketMessage(string TicketId, string Organization, int TicketCount)
{
    public const string QueueName = "conference.tickets";

    // Cả Server và Worker đều có thể khởi động trước.
    public static Task DeclareQueueAsync(IChannel channel, CancellationToken token) =>
        channel.QueueDeclareAsync(queue: QueueName, durable: true, exclusive: false,
            autoDelete: false, arguments: null, cancellationToken: token);
}
