using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Grading.Worker;

public sealed class GradingConsumer(IConfiguration config, ILogger<GradingConsumer> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = config["RabbitMq:HostName"] ?? "localhost",
            UserName = "guest",
            Password = "guest",
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
            ClientProvidedName = "Grading.Worker-" + StudentInfo.Mssv
        };
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await factory.CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
                await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false,
                    autoDelete: false, cancellationToken: stoppingToken);
                await channel.ExchangeDeclareAsync(MessagingNames.EventsExchange, ExchangeType.Topic,
                    durable: true, cancellationToken: stoppingToken);
                await channel.BasicQosAsync(0, 1, false, stoppingToken);
                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, ea) =>
                {
                    try
                    {
                        var job = JsonSerializer.Deserialize<GradingJob>(ea.Body.Span)
                            ?? throw new InvalidDataException("Empty grading job");
                        log.LogInformation("{Tag} Nhan submission #{Id}; cho cham diem", StudentInfo.Tag, job.SubmissionId);
                        await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                        var score = Math.Clamp((job.AnswerText.Trim().Length + 9) / 10, 3, 10);
                        var result = new SubmissionGraded(job.SubmissionId, job.AssignmentId, job.StudentId,
                            score, "Graded", DateTimeOffset.UtcNow, Environment.MachineName);
                        var body = JsonSerializer.SerializeToUtf8Bytes(result);
                        await channel.BasicPublishAsync(MessagingNames.EventsExchange, MessagingNames.GradedRoutingKey,
                            mandatory: false,
                            new BasicProperties { ContentType = "application/json", DeliveryMode = DeliveryModes.Persistent },
                            body, stoppingToken);
                        await channel.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
                        log.LogInformation("{Tag} Da cham submission #{Id}, score={Score}", StudentInfo.Tag, job.SubmissionId, score);
                    }
                    catch (Exception ex)
                    {
                        log.LogError(ex, "{Tag} Khong xu ly duoc grading job", StudentInfo.Tag);
                        await channel.BasicNackAsync(ea.DeliveryTag, false, false, stoppingToken);
                    }
                };
                await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer, stoppingToken);
                log.LogInformation("{Tag} Grading.Worker dang nghe {Queue}", StudentInfo.Tag, MessagingNames.GradingQueue);
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                log.LogWarning(ex, "{Tag} Chua ket noi duoc RabbitMQ; thu lai sau 5 giay", StudentInfo.Tag);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
