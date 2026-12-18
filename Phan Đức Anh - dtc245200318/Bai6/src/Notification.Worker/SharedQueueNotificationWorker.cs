using System.Text.Json;
using EduSubmit.Contracts;
using EduSubmit.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Notification.Worker;

public sealed class SharedQueueNotificationWorker : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<SharedQueueNotificationWorker> _logger;

    public SharedQueueNotificationWorker(IConfiguration configuration, ILogger<SharedQueueNotificationWorker> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMq:Host"] ?? Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost",
            Port = int.TryParse(_configuration["RabbitMq:Port"] ?? Environment.GetEnvironmentVariable("RABBITMQ_PORT"), out var port) ? port : 5672,
            UserName = _configuration["RabbitMq:User"] ?? Environment.GetEnvironmentVariable("RABBITMQ_USER") ?? "edusubmit",
            Password = _configuration["RabbitMq:Password"] ?? Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD") ?? "edusubmit_dev",
            AutomaticRecoveryEnabled = true,
            ClientProvidedName = "EduSubmit.Notification.Worker.SharedQueueDemo"
        };

        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await QueueTopology.DeclareAsync(channel, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            var body = delivery.Body.ToArray();
            var job = JsonSerializer.Deserialize<GradingJobMessage>(body);
            if (job is null)
            {
                await channel.BasicNackAsync(delivery.DeliveryTag, false, requeue: false, cancellationToken: stoppingToken);
                return;
            }

            _logger.LogWarning(
                "[Notification] lấy khỏi queue chung submission #{SubmissionId}; Grading.Worker không còn nhận được bài này",
                job.SubmissionId);
            await channel.BasicAckAsync(delivery.DeliveryTag, false, cancellationToken: stoppingToken);
        };

        await channel.BasicConsumeAsync(QueueTopology.QueueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
        _logger.LogInformation("Notification.Worker đang nghe CHUNG {QueueName} (chỉ để tái hiện BT4)", QueueTopology.QueueName);
        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
    }
}
