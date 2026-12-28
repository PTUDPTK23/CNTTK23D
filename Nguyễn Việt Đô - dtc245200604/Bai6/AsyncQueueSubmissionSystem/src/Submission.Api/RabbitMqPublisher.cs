using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

public sealed class RabbitMqPublisher(IConfiguration configuration)
{
    public async Task PublishAsync(GradingJobMessage job, CancellationToken ct)
    {
        var factory = new ConnectionFactory { HostName = configuration["RabbitMq:HostName"] ?? "localhost" };
        // Cho phep tach queue khi kiem thu, mac dinh van dung ten trong Contracts.
        var queue = configuration["RabbitMq:QueueName"] ?? MessagingNames.GradingQueue;
        // shortcut: mo connection moi moi lan nop theo giao trinh; tai lon thi tai su dung.
        await using var connection = await factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        await channel.QueueDeclareAsync(queue, durable: true, exclusive: false,
            autoDelete: false, arguments: null, cancellationToken: ct);
        var properties = new BasicProperties
        {
            ContentType = "application/json",
            MessageId = job.SubmissionId.ToString(),
            Persistent = true
        };
        await channel.BasicPublishAsync(string.Empty, queue, false, properties,
            JsonSerializer.SerializeToUtf8Bytes(job), ct);
    }
}
