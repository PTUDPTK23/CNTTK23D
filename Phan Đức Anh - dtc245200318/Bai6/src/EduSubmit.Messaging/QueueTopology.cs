using RabbitMQ.Client;

namespace EduSubmit.Messaging;

public static class QueueTopology
{
    public const string QueueName = "edusubmit.grading.jobs";
    public const int MaxPriority = 3;

    public static async Task DeclareAsync(IChannel channel, CancellationToken cancellationToken = default)
    {
        var arguments = new Dictionary<string, object?>
        {
            ["x-max-priority"] = MaxPriority
        };

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: arguments,
            cancellationToken: cancellationToken);
    }
}
