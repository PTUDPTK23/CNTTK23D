using System.Text.Encodings.Web;
using System.Text.Json;
using RabbitMQ.Client;
using Server.Models;

namespace Server.Services;

/// <summary>
/// Quản lý kết nối RabbitMQ và gửi thông điệp đặt suất ăn tới hàng đợi kitchen.orders.
/// </summary>
public sealed class RabbitMqOrderPublisher : IAsyncDisposable
{
    public const string DefaultQueueName = "kitchen.orders";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly ConnectionFactory _factory;
    private readonly string _queueName;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private IConnection? _connection;

    public RabbitMqOrderPublisher(IConfiguration configuration)
    {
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

    public async Task PublishOrderAsync(MealOrderMessage message, CancellationToken cancellationToken)
    {
        var connection = await GetOrCreateConnectionAsync(cancellationToken);

        var channelOptions = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);

        await using var channel = await connection.CreateChannelAsync(channelOptions, cancellationToken);

        await channel.QueueDeclareAsync(
            queue: _queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var body = JsonSerializer.SerializeToUtf8Bytes(message, JsonOptions);
        var properties = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent
        };

        // Gửi qua default exchange ("") với routingKey là tên hàng đợi kitchen.orders
        // và chờ broker xác nhận hoàn tất trước khi trả kết quả gRPC.
        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: _queueName,
            mandatory: true,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);
    }

    private async Task<IConnection> GetOrCreateConnectionAsync(CancellationToken cancellationToken)
    {
        if (_connection is { IsOpen: true })
        {
            return _connection;
        }

        await _connectionLock.WaitAsync(cancellationToken);
        try
        {
            if (_connection is { IsOpen: true })
            {
                return _connection;
            }

            if (_connection is not null)
            {
                await _connection.DisposeAsync();
            }

            _connection = await _factory.CreateConnectionAsync(cancellationToken);
            return _connection;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }

        _connectionLock.Dispose();
    }
}
