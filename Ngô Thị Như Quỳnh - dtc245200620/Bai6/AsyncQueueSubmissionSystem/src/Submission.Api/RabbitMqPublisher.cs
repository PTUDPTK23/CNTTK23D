using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

sealed class RabbitMqPublisher(IConfiguration configuration)
{
    public async Task Publish(GradingJobMessage job, CancellationToken ct)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMq:HostName"] ?? "localhost",
            RequestedConnectionTimeout = TimeSpan.FromSeconds(3)
        };
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(8));
        var token = timeout.Token;
        await using var connection = await factory.CreateConnectionAsync("Submission.Api", token);
        await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true, true), token);
        await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false,
            autoDelete: false, cancellationToken: token);
        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            MessageId = job.SubmissionId.ToString()
        };
        await channel.BasicPublishAsync("", MessagingNames.GradingQueue, true, properties,
            JsonSerializer.SerializeToUtf8Bytes(job), token);
    }
}