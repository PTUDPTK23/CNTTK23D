using System.Globalization;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Grading.Worker;

public sealed class Worker(IConfiguration configuration, ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var hostName = configuration["RabbitMq:HostName"] ?? "localhost";
        var factory = new ConnectionFactory
        {
            HostName = hostName,
            ClientProvidedName = $"Grading.Worker-{StudentInfo.Mssv}"
        };

        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: MessagingNames.GradingQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await channel.ExchangeDeclareAsync(
            exchange: MessagingNames.SubmissionEventsExchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            var json = Encoding.UTF8.GetString(eventArgs.Body.Span);
            var job = JsonSerializer.Deserialize<GradingJobMessage>(json);
            if (job is null)
            {
                await channel.BasicNackAsync(eventArgs.DeliveryTag, false, false, stoppingToken);
                return;
            }

            var score = Grade(job.AnswerText);
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);

            var gradedEvent = new SubmissionGradedEvent(
                job.SubmissionId,
                job.AssignmentId,
                job.StudentId,
                score,
                "Graded",
                DateTimeOffset.UtcNow);

            var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(gradedEvent));
            var props = new BasicProperties
            {
                ContentType = "application/json",
                MessageId = gradedEvent.SubmissionId.ToString(CultureInfo.InvariantCulture),
                Type = nameof(SubmissionGradedEvent),
                Persistent = true
            };

            await channel.BasicPublishAsync(
                exchange: MessagingNames.SubmissionEventsExchange,
                routingKey: MessagingNames.SubmissionGradedRoutingKey,
                mandatory: false,
                basicProperties: props,
                body: body,
                cancellationToken: stoppingToken);

            logger.LogInformation("{Tag} Da cham submission {SubmissionId}: score={Score}. Da phat event submission.graded.",
                StudentInfo.Tag, job.SubmissionId, score);

            await channel.BasicAckAsync(eventArgs.DeliveryTag, false, stoppingToken);
        };

        await channel.BasicConsumeAsync(queue: MessagingNames.GradingQueue, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
        logger.LogInformation("{Tag} Grading.Worker dang nghe job va se phat event submission.graded.", StudentInfo.Tag);
        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
    }

    private static int Grade(string answerText)
    {
        var len = answerText.Trim().Length;
        return len >= 80 ? 10 : len >= 40 ? 8 : len >= 12 ? 6 : 3;
    }
}