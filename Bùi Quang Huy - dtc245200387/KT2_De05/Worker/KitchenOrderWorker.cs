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
/// Worker chạy độc lập, lắng nghe hàng đợi kitchen.orders và xử lý từng phiếu đặt suất ăn.
/// </summary>
public sealed class KitchenOrderWorker : BackgroundService
{
    public const string DefaultQueueName = "kitchen.orders";

    private static readonly UTF8Encoding Utf8Strict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ConnectionFactory _factory;
    private readonly string _queueName;
    private readonly ILogger<KitchenOrderWorker> _logger;

    public KitchenOrderWorker(IConfiguration configuration, ILogger<KitchenOrderWorker> logger)
    {
        _logger = logger;
        _factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMq:HostName"] ?? "localhost",
            Port = configuration.GetValue<int?>("RabbitMq:Port") ?? 5672
        };

        var userName = configuration["RabbitMq:UserName"];
        if (!string.IsNullOrWhiteSpace(userName))
        {
            _factory.UserName = userName;
        }

        var password = configuration["RabbitMq:Password"];
        if (!string.IsNullOrWhiteSpace(password))
        {
            _factory.Password = password;
        }

        _queueName = configuration["RabbitMq:QueueName"] ?? DefaultQueueName;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Worker khởi động, chuẩn bị kết nối RabbitMQ tại {HostName}:{Port} (hàng đợi '{QueueName}').",
            _factory.HostName,
            _factory.Port,
            _queueName);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await _factory.CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

                // Khai báo hàng đợi trước khi đăng ký consumer để Worker có thể khởi động trước Server.
                await channel.QueueDeclareAsync(
                    queue: _queueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null,
                    cancellationToken: stoppingToken);

                await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

                var disconnectedTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                using var registration = stoppingToken.Register(() => disconnectedTcs.TrySetCanceled(stoppingToken));

                connection.ConnectionShutdownAsync += (_, _) =>
                {
                    disconnectedTcs.TrySetResult();
                    return Task.CompletedTask;
                };

                channel.ChannelShutdownAsync += (_, _) =>
                {
                    disconnectedTcs.TrySetResult();
                    return Task.CompletedTask;
                };

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, ea) => await HandleDeliveryAsync(channel, ea, stoppingToken);

                await channel.BasicConsumeAsync(
                    queue: _queueName,
                    autoAck: false,
                    consumer: consumer,
                    cancellationToken: stoppingToken);

                _logger.LogInformation("Worker đã đăng ký consumer trên '{QueueName}' (autoAck=false).", _queueName);

                await disconnectedTcs.Task;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    "Không thể kết nối hoặc bị ngắt kết nối RabbitMQ ({Message}). Thử kết nối lại sau 2 giây...",
                    ex.Message);

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    private async Task HandleDeliveryAsync(IChannel channel, BasicDeliverEventArgs ea, CancellationToken stoppingToken)
    {
        var bodyBytes = ea.Body.ToArray();
        MealOrderMessage? order;

        try
        {
            var json = Utf8Strict.GetString(bodyBytes);
            order = JsonSerializer.Deserialize<MealOrderMessage>(json, JsonOptions);
        }
        catch (Exception ex) when (ex is JsonException or DecoderFallbackException)
        {
            Console.Error.WriteLine($"[Lỗi JSON] Thông điệp sai cú pháp (DeliveryTag={ea.DeliveryTag}), từ chối với requeue=false: {ex.Message}");
            await SafeRejectAsync(channel, ea.DeliveryTag, requeue: false);
            return;
        }

        if (order is null ||
            string.IsNullOrWhiteSpace(order.TicketCode) ||
            string.IsNullOrWhiteSpace(order.GroupName) ||
            order.MealCount < 1)
        {
            Console.Error.WriteLine($"[Dữ liệu không hợp lệ] Phiếu thiếu thông tin hợp lệ (DeliveryTag={ea.DeliveryTag}), từ chối với requeue=false.");
            await SafeRejectAsync(channel, ea.DeliveryTag, requeue: false);
            return;
        }

        Console.WriteLine($"Mã phiếu: {order.TicketCode} | Tên đoàn: {order.GroupName} | Số suất ăn: {order.MealCount}");

        if (channel.IsOpen)
        {
            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
        }
    }

    private static async Task SafeRejectAsync(IChannel channel, ulong deliveryTag, bool requeue)
    {
        if (channel.IsOpen)
        {
            await channel.BasicRejectAsync(deliveryTag, requeue: requeue, cancellationToken: CancellationToken.None);
        }
    }
}
