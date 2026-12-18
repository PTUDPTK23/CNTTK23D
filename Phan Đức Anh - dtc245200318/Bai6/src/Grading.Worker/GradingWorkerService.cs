using System.Text.Json;
using System.Net.Http.Json;
using EduSubmit.Contracts;
using EduSubmit.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Grading.Worker;

public sealed class GradingWorkerService : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<GradingWorkerService> _logger;
    private readonly string _workerName;
    private readonly int _delaySeconds;

    public GradingWorkerService(
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        ILogger<GradingWorkerService> logger)
    {
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _workerName = Environment.GetEnvironmentVariable("WORKER_NAME") ?? "W1";
        _delaySeconds = int.TryParse(Environment.GetEnvironmentVariable("GRADING_DELAY_SECONDS"), out var seconds)
            ? Math.Clamp(seconds, 0, 60)
            : 2;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        IConnection? connection = null;
        IChannel? channel = null;

        try
        {
            (connection, channel) = await ConnectWithRetryAsync(stoppingToken);
            await QueueTopology.DeclareAsync(channel, stoppingToken);
            await channel.BasicQosAsync(0, 1, global: false, cancellationToken: stoppingToken);

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += async (_, delivery) =>
                await HandleDeliveryAsync(channel, delivery, stoppingToken);

            await channel.BasicConsumeAsync(
                queue: QueueTopology.QueueName,
                autoAck: false,
                consumer: consumer,
                cancellationToken: stoppingToken);

            _logger.LogInformation(
                "[{Worker}] đang nghe {Queue}; prefetch=1, delay={Delay}s",
                _workerName,
                QueueTopology.QueueName,
                _delaySeconds);

            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("[{Worker}] dừng; thông điệp chưa ACK sẽ được RabbitMQ giao lại", _workerName);
        }
        finally
        {
            if (channel is not null)
            {
                await channel.DisposeAsync();
            }

            if (connection is not null)
            {
                await connection.DisposeAsync();
            }
        }
    }

    private async Task HandleDeliveryAsync(IChannel channel, BasicDeliverEventArgs delivery, CancellationToken stoppingToken)
    {
        var body = delivery.Body.ToArray();
        GradingJobMessage? job;

        try
        {
            job = JsonSerializer.Deserialize<GradingJobMessage>(body);
        }
        catch (JsonException exception)
        {
            _logger.LogError(exception, "[{Worker}] thông điệp JSON lỗi; loại khỏi hàng đợi", _workerName);
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
            return;
        }

        if (job is null || string.IsNullOrWhiteSpace(job.StudentId) || string.IsNullOrWhiteSpace(job.AnswerText))
        {
            _logger.LogError("[{Worker}] thông điệp thiếu dữ liệu; loại khỏi hàng đợi", _workerName);
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
            return;
        }

        _logger.LogInformation(
            "[{Worker}] nhận #{SubmissionId} (priority={Priority}){Redelivery}; chấm {Delay}s...",
            _workerName,
            job.SubmissionId,
            job.Priority,
            delivery.Redelivered ? " - GIAO LẠI" : string.Empty,
            _delaySeconds);

        try
        {
            await Task.Delay(TimeSpan.FromSeconds(_delaySeconds), stoppingToken);
            var score = CalculateScore(job.AnswerText);
            var result = new GradeResultRequest(score, _workerName, DateTimeOffset.UtcNow);
            var client = _httpClientFactory.CreateClient("SubmissionApi");
            using var response = await client.PutAsJsonAsync(
                $"api/submissions/{job.SubmissionId}/result",
                result,
                stoppingToken);
            response.EnsureSuccessStatusCode();

            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
            _logger.LogInformation(
                "[{Worker}] đã chấm #{SubmissionId}: score={Score}, student={StudentId}, priority={Priority}",
                _workerName,
                job.SubmissionId,
                score,
                job.StudentId,
                job.Priority);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("[{Worker}] dừng giữa lúc chấm #{SubmissionId}; để broker giao lại", _workerName, job.SubmissionId);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[{Worker}] lỗi khi chấm #{SubmissionId}; yêu cầu giao lại", _workerName, job.SubmissionId);
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true, cancellationToken: stoppingToken);
        }
    }

    private async Task<(IConnection Connection, IChannel Channel)> ConnectWithRetryAsync(CancellationToken cancellationToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMq:Host"] ?? Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost",
            Port = int.TryParse(_configuration["RabbitMq:Port"] ?? Environment.GetEnvironmentVariable("RABBITMQ_PORT"), out var port) ? port : 5672,
            UserName = _configuration["RabbitMq:User"] ?? Environment.GetEnvironmentVariable("RABBITMQ_USER") ?? "edusubmit",
            Password = _configuration["RabbitMq:Password"] ?? Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD") ?? "edusubmit_dev",
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
            ClientProvidedName = $"EduSubmit.Grading.Worker.{_workerName}"
        };

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var connection = await factory.CreateConnectionAsync(cancellationToken);
                var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
                return (connection, channel);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(exception, "[{Worker}] RabbitMQ chưa sẵn sàng; thử lại sau 3 giây", _workerName);
                await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        throw new InvalidOperationException("Không thể kết nối RabbitMQ.");
    }

    private static int CalculateScore(string answerText)
    {
        var wordCount = answerText.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        return Math.Clamp(wordCount / 2, 0, 10);
    }
}
