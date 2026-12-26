using System.Globalization;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

namespace Submission.Api;

public sealed class RabbitMqPublisher(IConfiguration configuration)
{
    private readonly ConnectionFactory _factory = new()
    {
        HostName = configuration["RabbitMQ:HostName"] ?? "localhost",
        VirtualHost = configuration["RabbitMQ:VirtualHost"] ?? "/",
        ClientProvidedName = "EduSubmit Submission.Api",
        AutomaticRecoveryEnabled = false,
        RequestedConnectionTimeout = TimeSpan.FromSeconds(3)
    };

    public async Task PublishAsync(GradingJobMessage job, CancellationToken ct)
    {
        await using var connection = await _factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            ct);
        await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true,
            exclusive: false, autoDelete: false, cancellationToken: ct);

        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            MessageId = job.SubmissionId.ToString(CultureInfo.InvariantCulture)
        };
        await channel.BasicPublishAsync(exchange: string.Empty, routingKey: MessagingNames.GradingQueue,
            mandatory: true, basicProperties: properties, body: JsonSerializer.SerializeToUtf8Bytes(job),
            cancellationToken: ct);
    }
}
