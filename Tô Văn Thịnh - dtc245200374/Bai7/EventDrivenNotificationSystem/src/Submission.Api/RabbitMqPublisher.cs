using System.Globalization;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

namespace Submission.Api;

public sealed class RabbitMqPublisher(IConfiguration configuration)
{
    public async Task PublishAsync(GradingJobMessage job, CancellationToken cancellationToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMq:HostName"] ?? "localhost",
            Port = configuration.GetValue("RabbitMq:Port", 5672),
            ClientProvidedName = $"Submission.Api-{StudentInfo.Mssv}"
        };

        await using var connection = await factory.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true),
            cancellationToken);

        await channel.QueueDeclareAsync(
            queue: MessagingNames.GradingQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var properties = new BasicProperties
        {
            ContentType = "application/json",
            MessageId = job.SubmissionId.ToString(CultureInfo.InvariantCulture),
            Persistent = true
        };

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: MessagingNames.GradingQueue,
            mandatory: true,
            basicProperties: properties,
            body: JsonSerializer.SerializeToUtf8Bytes(job),
            cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: MessagingNames.SubmissionEventsExchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var receivedEvent = new SubmissionReceivedEvent(
            job.SubmissionId,
            job.AssignmentId,
            job.StudentId,
            "Processing",
            job.SubmittedAt);

        await channel.BasicPublishAsync(
            exchange: MessagingNames.SubmissionEventsExchange,
            routingKey: MessagingNames.SubmissionReceivedRoutingKey,
            mandatory: false,
            basicProperties: new BasicProperties
            {
                ContentType = "application/json",
                MessageId = job.SubmissionId.ToString(CultureInfo.InvariantCulture),
                Type = MessagingNames.SubmissionReceivedRoutingKey,
                Persistent = true
            },
            body: JsonSerializer.SerializeToUtf8Bytes(receivedEvent),
            cancellationToken: cancellationToken);
    }
}
