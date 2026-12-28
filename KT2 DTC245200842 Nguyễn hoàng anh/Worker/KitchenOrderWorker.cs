using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

namespace Worker;

public sealed record MealOrderMessage(string? TicketId, string? GroupName, int MealCount);

public sealed class KitchenOrderWorker : BackgroundService
{
    public const string QueueName = "kitchen.orders";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly string _hostName;
    private readonly ILogger<KitchenOrderWorker> _logger;

    public KitchenOrderWorker(
        IConfiguration configuration,
        ILogger<KitchenOrderWorker> logger)
    {
        _hostName = configuration["RabbitMQ:HostName"] ?? "localhost";
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _hostName
        };

        await using var connection = await ConnectWithRetryAsync(factory, stoppingToken);
        if (connection is null)
        {
            return;
        }

        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var payload = Encoding.UTF8.GetString(ea.Body.Span);
            MealOrderMessage? order;

            try
            {
                order = JsonSerializer.Deserialize<MealOrderMessage>(payload, JsonOptions);
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "JSON sai cú pháp, từ chối thông điệp (requeue=false): {Payload}", payload);
                await channel.BasicRejectAsync(
                    deliveryTag: ea.DeliveryTag,
                    requeue: false,
                    cancellationToken: CancellationToken.None);
                return;
            }

            if (order is null ||
                string.IsNullOrWhiteSpace(order.TicketId) ||
                string.IsNullOrWhiteSpace(order.GroupName) ||
                order.MealCount < 1)
            {
                _logger.LogError("Dữ liệu phiếu không hợp lệ, từ chối thông điệp (requeue=false): {Payload}", payload);
                await channel.BasicRejectAsync(
                    deliveryTag: ea.DeliveryTag,
                    requeue: false,
                    cancellationToken: CancellationToken.None);
                return;
            }

            Console.WriteLine($"Mã phiếu: {order.TicketId} | Tên đoàn: {order.GroupName} | Số suất ăn: {order.MealCount}");

            await channel.BasicAckAsync(
                deliveryTag: ea.DeliveryTag,
                multiple: false,
                cancellationToken: CancellationToken.None);
        };

        await channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation("Worker đang lắng nghe hàng đợi '{QueueName}' trên {HostName}.", QueueName, _hostName);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Dừng bình thường khi nhận tín hiệu tắt host.
        }
    }

    private async Task<IConnection?> ConnectWithRetryAsync(
        ConnectionFactory factory,
        CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                return await factory.CreateConnectionAsync(stoppingToken);
            }
            catch (BrokerUnreachableException ex)
            {
                _logger.LogWarning(ex, "Chưa kết nối được RabbitMQ tại {HostName}, thử lại sau 2 giây...", _hostName);
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return null;
                }
            }
        }

        return null;
    }
}
