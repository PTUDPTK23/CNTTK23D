using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskProcessor;

public sealed class QueueWorker(
    IConnection connection,
    IConfiguration configuration,
    ILogger<QueueWorker> logger)
    : BackgroundService
{
    private readonly string _name = configuration["Worker:Name"] ?? "W1";
    private readonly ushort _prefetchCount = configuration.GetValue<ushort>("Worker:PrefetchCount", 1);
    private readonly int _delaySeconds = configuration.GetValue<int>("Worker:DelaySeconds", 2);
    private int _completed;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_prefetchCount == 0 || _delaySeconds < 0)
        {
            throw new InvalidOperationException(
                "Worker:PrefetchCount must be positive and Worker:DelaySeconds must not be negative.");
        }

        await using var channel = await connection.CreateChannelAsync(
            cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: QueueNames.TaskQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: _prefetchCount,
            global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += (_, delivery) => HandleDeliveryAsync(channel, delivery, stoppingToken);

        await channel.BasicConsumeAsync(
            queue: QueueNames.TaskQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation(
            "[{Worker}] Dang lang nghe {Queue} tai {Host}:{Port} (delay={Delay}s, prefetch={Prefetch}).",
            _name, QueueNames.TaskQueue, connection.Endpoint.HostName, connection.Endpoint.Port,
            _delaySeconds, _prefetchCount);
        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
    }

    private async Task HandleDeliveryAsync(
        IChannel channel,
        BasicDeliverEventArgs delivery,
        CancellationToken stoppingToken)
    {
        TaskMessage? message;
        try
        {
            var json = Encoding.UTF8.GetString(delivery.Body.Span);
            message = JsonSerializer.Deserialize<TaskMessage>(json);
        }
        catch (JsonException)
        {
            message = null;
        }

        if (message is null || string.IsNullOrWhiteSpace(message.TaskId)
            || string.IsNullOrWhiteSpace(message.TaskName))
        {
            await channel.BasicNackAsync(
                delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
            logger.LogWarning("[{Worker}] Thong diep hong (tag {Tag}): NACK requeue=false.", _name, delivery.DeliveryTag);
            return;
        }

        if (!delivery.Redelivered && message.TaskName.StartsWith("tam-thoi ", StringComparison.OrdinalIgnoreCase))
        {
            await channel.BasicNackAsync(
                delivery.DeliveryTag, multiple: false, requeue: true, cancellationToken: stoppingToken);
            logger.LogWarning("[{Worker}] {TaskId} loi tam thoi: NACK requeue=true.", _name, message.TaskId);
            return;
        }

        logger.LogInformation(
            "[{Worker}] Nhan {TaskId}: {TaskName}{Redelivery}. Dang xu ly {Delay} giay...",
            _name,
            message.TaskId,
            message.TaskName,
            delivery.Redelivered ? " (GIAO LAI)" : "",
            _delaySeconds);

        await Task.Delay(TimeSpan.FromSeconds(_delaySeconds), stoppingToken);
        await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
        logger.LogInformation("[{Worker}] Xong {TaskId}: ACK. Tong da xu ly: {Total}.", _name, message.TaskId, ++_completed);
    }
}
