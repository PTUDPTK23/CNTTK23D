using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Grpc.Core;
using RabbitMQ.Client;
using Tickets.Grpc;

namespace Server.Services;

public sealed record TicketMessage(
    [property: JsonPropertyName("ticketCode")] string TicketCode,
    [property: JsonPropertyName("unitName")] string UnitName,
    [property: JsonPropertyName("quantity")] int Quantity);

public sealed class TicketPublisher : IAsyncDisposable
{
    public const string QueueName = "conference.tickets";

    private readonly ConnectionFactory _factory = new() { HostName = "localhost" };
    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private IConnection? _connection;

    public async Task PublishAsync(TicketMessage message, CancellationToken cancellationToken)
    {
        var connection = await GetConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var json = JsonSerializer.Serialize(message);
        var body = Encoding.UTF8.GetBytes(json);

        var properties = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent
        };

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: QueueName,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);
    }

    private async Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken)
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

public sealed class TicketGrpcService : TicketService.TicketServiceBase
{
    private readonly TicketPublisher _publisher;
    private readonly ILogger<TicketGrpcService> _logger;

    public TicketGrpcService(TicketPublisher publisher, ILogger<TicketGrpcService> logger)
    {
        _publisher = publisher;
        _logger = logger;
    }

    public override async Task<TicketReply> RequestTickets(TicketRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.UnitName))
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "Tên đơn vị không được để trống hoặc chỉ chứa khoảng trắng."));
        }

        if (request.Quantity < 1)
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "Số vé phải lớn hơn hoặc bằng 1."));
        }

        var unitName = request.UnitName.Trim();
        var ticketCode = $"PHIEU-{Guid.NewGuid():N}"[..14].ToUpperInvariant();
        var message = new TicketMessage(ticketCode, unitName, request.Quantity);

        await _publisher.PublishAsync(message, context.CancellationToken);

        _logger.LogInformation(
            "Đã gửi phiếu {TicketCode} cho đơn vị {UnitName} ({Quantity} vé) vào hàng đợi {QueueName}.",
            ticketCode, unitName, request.Quantity, TicketPublisher.QueueName);

        return new TicketReply
        {
            TicketCode = ticketCode
        };
    }
}
