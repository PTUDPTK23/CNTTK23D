using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Grading.Worker;

public sealed class GradingQueueWorker(
    IConnection connection,
    IConfiguration configuration,
    ILogger<GradingQueueWorker> logger) : BackgroundService
{
    private readonly string _name = configuration["Worker:Name"] ?? "G1";
    private readonly int _delaySeconds = configuration.GetValue("Worker:DelaySeconds", 2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(
            GradingQueue.Name,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);
        await channel.BasicQosAsync(0, 1, false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            GradingJob? job;
            try
            {
                job = JsonSerializer.Deserialize<GradingJob>(Encoding.UTF8.GetString(delivery.Body.Span));
            }
            catch (JsonException)
            {
                job = null;
            }

            if (job is null ||
                string.IsNullOrWhiteSpace(job.SubmissionId) ||
                string.IsNullOrWhiteSpace(job.AnswerText) ||
                job.Priority is < 1 or > 3)
            {
                logger.LogWarning("[{Worker}] Malformed grading job; NACK without requeue.", _name);
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
                return;
            }

            logger.LogInformation(
                "[{Worker}] Grading {SubmissionId}, priority {Priority}; processing for {DelaySeconds}s.",
                _name, job.SubmissionId, job.Priority, _delaySeconds);

            await Task.Delay(TimeSpan.FromSeconds(_delaySeconds), stoppingToken);

            var score = Math.Clamp(job.AnswerText.Length / 20, 1, 10);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
            logger.LogInformation(
                "[{Worker}] Graded {SubmissionId}: score {Score}/10, priority {Priority}; ACK.",
                _name, job.SubmissionId, score, job.Priority);
        };

        await channel.BasicConsumeAsync(
            queue: GradingQueue.Name,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation("[{Worker}] Listening on queue {Queue}.", _name, GradingQueue.Name);
        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("[{Worker}] Stopped.", _name);
        }
    }
}
