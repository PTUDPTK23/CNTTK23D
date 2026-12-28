using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Grading.Worker;

public sealed class GradingQueueWorker(IConnection connection, ILogger<GradingQueueWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true,
            exclusive: false, autoDelete: false, arguments: null, cancellationToken: stoppingToken);
        await channel.BasicQosAsync(0, 1, false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                var job = JsonSerializer.Deserialize<GradingJobMessage>(delivery.Body.Span)
                    ?? throw new InvalidDataException("Message rỗng");
                if (delivery.Redelivered)
                    logger.LogWarning("GIAO LẠI: submission {Id}", job.SubmissionId);
                // AnswerText null is intentionally left unacked so it can be inspected/retried.
                var length = job.AnswerText.Length;
                logger.LogInformation("Nhận bài {Id} của {StudentId}", job.SubmissionId, job.StudentId);
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                var score = length >= 80 ? 10 : length >= 40 ? 8 : length >= 12 ? 6 : 3;
                logger.LogInformation("Chấm xong bài {Id}: {Score} điểm", job.SubmissionId, score);
                await channel.BasicAckAsync(delivery.DeliveryTag, false, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Lỗi xử lý delivery {Tag}; giữ Unacked để kiểm tra hoặc giao lại", delivery.DeliveryTag);
            }
        };
        await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer, stoppingToken);
        logger.LogInformation("Grading.Worker đang nghe {Queue}", MessagingNames.GradingQueue);
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
