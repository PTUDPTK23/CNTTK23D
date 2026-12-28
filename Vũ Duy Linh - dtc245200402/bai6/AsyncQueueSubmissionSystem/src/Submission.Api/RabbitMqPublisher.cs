using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using EduSubmit.Contracts;
using RabbitMQ.Client;

namespace Submission.Api;

public sealed class RabbitMqPublisher
{
    private readonly string _hostName;

    public RabbitMqPublisher(IConfiguration configuration)
    {
        _hostName =
            configuration["RabbitMq:HostName"] ?? "localhost";
    }

    public async Task PublishAsync(
        GradingJobMessage job,
        CancellationToken ct)
    {
        // 1. Tạo ConnectionFactory
        var factory = new ConnectionFactory
        {
            HostName = _hostName
        };

        // 2. Tạo Connection
        await using var connection =
            await factory.CreateConnectionAsync(ct);

        // 3. Tạo Channel
        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: ct);

        // 4. Khai báo Queue
        await channel.QueueDeclareAsync(
            queue: MessagingNames.GradingQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: ct);

        // 5. Serialize thành JSON và byte UTF-8
        var body = Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(job));

        // 6. Thiết lập thuộc tính message
        var properties = new BasicProperties
        {
            ContentType = "application/json",
            MessageId = job.SubmissionId.ToString(),
            Persistent = true
        };

        // 7. Publish đến RabbitMQ
        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: MessagingNames.GradingQueue,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: ct);
    }
}