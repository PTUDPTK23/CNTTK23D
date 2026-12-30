using System.Text.Json;
using RabbitMQ.Client;

namespace Server;

// Noi dung thong diep JSON. Worker khai bao record rieng, khop nhau qua ten truong.
public sealed record MaterialTicket(string TicketId, string ItemCode, int Quantity);

// Giu 1 ket noi va 1 channel dung lai cho moi lan gui
public sealed class MaterialsPublisher : IAsyncDisposable
{
    private const string QueueName = "workshop.materials";

    private readonly ConnectionFactory _factory = new() { HostName = "localhost" };
    private readonly SemaphoreSlim _lock = new(1, 1); // channel khong duoc dung dong thoi
    private IConnection? _connection;
    private IChannel? _channel;

    public async Task PublishAsync(MaterialTicket ticket, CancellationToken ct)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(ticket, JsonSerializerOptions.Web);
        var properties = new BasicProperties { ContentType = "application/json", Persistent = true };

        await _lock.WaitAsync(ct);
        try
        {
            var channel = await GetChannelAsync(ct);

            // Default exchange = chuoi rong; routing key = ten hang doi.
            // Channel bat publisher confirm nen await chi xong khi RabbitMQ bao da nhan.
            await channel.BasicPublishAsync(exchange: "", routingKey: QueueName, mandatory: true,
                basicProperties: properties, body: body, cancellationToken: ct);
        }
        finally
        {
            _lock.Release();
        }
    }

    // Ket noi o lan gui dau tien, va ket noi lai neu channel da dong
    private async Task<IChannel> GetChannelAsync(CancellationToken ct)
    {
        if (_channel is { IsOpen: true }) return _channel;

        await CloseAsync();
        _connection = await _factory.CreateConnectionAsync(ct);
        _channel = await _connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true), ct);

        // Tham so phai giong het ben Worker, neu khac RabbitMQ bao loi PRECONDITION_FAILED
        await _channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: ct);
        return _channel;
    }

    private async Task CloseAsync()
    {
        if (_channel is not null) await _channel.DisposeAsync();
        if (_connection is not null) await _connection.DisposeAsync();
        _channel = null;
        _connection = null;
    }

    public async ValueTask DisposeAsync() => await CloseAsync();
}
