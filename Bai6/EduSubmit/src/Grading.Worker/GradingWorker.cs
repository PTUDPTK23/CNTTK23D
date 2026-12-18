using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Grading.Worker;

public sealed class GradingWorker(ILogger<GradingWorker> logger, IConfiguration configuration) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMq:HostName"] ?? "localhost",
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(5)
        };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false,
            autoDelete: false, cancellationToken: stoppingToken);
        await channel.BasicQosAsync(0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

        var workerName = Environment.GetEnvironmentVariable("WORKER_NAME") ?? Environment.MachineName;
        var delaySeconds = int.TryParse(configuration["Grading:DelaySeconds"], out var value) ? Math.Clamp(value, 0, 120) : 2;
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            GradingJobMessage? job;
            try
            {
                job = JsonSerializer.Deserialize<GradingJobMessage>(Encoding.UTF8.GetString(delivery.Body.Span));
                if (job is null || string.IsNullOrWhiteSpace(job.AnswerText))
                    throw new JsonException("Thông điệp thiếu dữ liệu chấm.");
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Thông điệp hỏng; NACK không đưa lại queue.");
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                return;
            }

            try
            {
                var score = Grade(job.AnswerText);
                logger.LogInformation("[{Worker}] Nhận submission {Id}; bắt đầu chấm.", workerName, job.SubmissionId);
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);
                logger.LogInformation("[{Worker}] Da cham submission {Id}: score={Score}, student={StudentId}",
                    workerName, job.SubmissionId, score, job.StudentId);
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi tạm thời khi chấm submission {Id}; đưa lại queue.", job.SubmissionId);
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true, cancellationToken: stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer, cancellationToken: stoppingToken);
        logger.LogInformation("[{Worker}] Đang nghe {Queue}; Ctrl+C để dừng.", workerName, MessagingNames.GradingQueue);
        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
    }

    private static int Grade(string answer) => answer.Length switch
    {
        >= 80 => 10,
        >= 40 => 8,
        >= 12 => 6,
        _ => 3
    };
}
