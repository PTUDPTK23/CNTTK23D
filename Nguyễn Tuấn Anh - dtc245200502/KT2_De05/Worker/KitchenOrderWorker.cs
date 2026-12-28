using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Worker.Models;

namespace Worker;

/// <summary>
/// Worker chạy độc lập tiêu thụ phiếu đặt suất ăn từ hàng đợi kitchen.orders.
/// </summary>
public sealed class KitchenOrderWorker : BackgroundService
{
    public const string DefaultQueueName = "kitchen.orders";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ConnectionFactory _connectionFactory;
    private readonly string _queueName;
    private readonly ILogger<KitchenOrderWorker> _logger;

    public KitchenOrderWorker(
        IConfiguration configuration,
        ILogger<KitchenOrderWorker> logger)
    {
        var hostName = configuration["RabbitMQ:HostName"] ?? "localhost";
        var port = int.TryParse(configuration["RabbitMQ:Port"], out var configuredPort) ? configuredPort : 5672;
        _queueName = configuration["RabbitMQ:QueueName"] ?? DefaultQueueName;
        _logger = logger;

        _connectionFactory = new ConnectionFactory
        {
            HostName = hostName,
            Port = port,
            AutomaticRecoveryEnabled = true,
            TopologyRecoveryEnabled = true
        };
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await _connectionFactory.CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

                await channel.QueueDeclareAsync(
                    queue: _queueName,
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
                consumer.ReceivedAsync += (_, eventArgs) => HandleDeliveryAsync(channel, eventArgs, stoppingToken);

                await channel.BasicConsumeAsync(
                    queue: _queueName,
                    autoAck: false,
                    consumer: consumer,
                    cancellationToken: stoppingToken);

                _logger.LogInformation("Worker đã kết nối RabbitMQ và đang lắng nghe hàng đợi '{QueueName}'.", _queueName);

                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Chưa kết nối được RabbitMQ, thử lại sau 2 giây...");
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }

    private async Task HandleDeliveryAsync(
        IChannel channel,
        BasicDeliverEventArgs eventArgs,
        CancellationToken stoppingToken)
    {
        try
        {
            var json = Encoding.UTF8.GetString(eventArgs.Body.Span);
            var order = JsonSerializer.Deserialize<MealOrderMessage>(json, JsonOptions);

            if (order is null ||
                string.IsNullOrWhiteSpace(order.TicketCode) ||
                string.IsNullOrWhiteSpace(order.GroupName) ||
                order.MealCount < 1)
            {
                throw new JsonException("Thông điệp JSON thiếu trường bắt buộc hoặc dữ liệu không hợp lệ.");
            }

            Console.WriteLine($"Phiếu: {order.TicketCode} | Đoàn: {order.GroupName} | Số suất ăn: {order.MealCount}");

            await channel.BasicAckAsync(
                deliveryTag: eventArgs.DeliveryTag,
                multiple: false,
                cancellationToken: stoppingToken);
        }
        catch (JsonException ex)
        {
            _logger.LogError(
                ex,
                "JSON sai cú pháp hoặc không hợp lệ (deliveryTag={DeliveryTag}). Từ chối với requeue=false.",
                eventArgs.DeliveryTag);

            await TryRejectWithoutRequeueAsync(channel, eventArgs.DeliveryTag, stoppingToken);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogError(
                ex,
                "Lỗi khi xử lý thông điệp (deliveryTag={DeliveryTag}). Từ chối với requeue=false.",
                eventArgs.DeliveryTag);

            await TryRejectWithoutRequeueAsync(channel, eventArgs.DeliveryTag, stoppingToken);
        }
    }

    private async Task TryRejectWithoutRequeueAsync(
        IChannel channel,
        ulong deliveryTag,
        CancellationToken stoppingToken)
    {
        try
        {
            if (channel.IsOpen)
            {
                await channel.BasicRejectAsync(
                    deliveryTag: deliveryTag,
                    requeue: false,
                    cancellationToken: stoppingToken);
            }
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Không thể từ chối thông điệp (deliveryTag={DeliveryTag}).", deliveryTag);
        }
    }
}
