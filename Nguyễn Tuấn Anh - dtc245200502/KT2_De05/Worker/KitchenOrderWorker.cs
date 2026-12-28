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

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += (_, eventArgs) => HandleDeliveryAsync(eventArgs);

                await channel.BasicConsumeAsync(
                    queue: _queueName,
                    autoAck: true,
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

    private Task HandleDeliveryAsync(
        BasicDeliverEventArgs eventArgs)
    {
        var json = Encoding.UTF8.GetString(eventArgs.Body.Span);
        var order = JsonSerializer.Deserialize<MealOrderMessage>(json, JsonOptions);

        if (order is not null)
        {
            Console.WriteLine($"Phiếu: {order.TicketCode} | Đoàn: {order.GroupName} | Số suất ăn: {order.MealCount}");
        }

        return Task.CompletedTask;
    }
}
