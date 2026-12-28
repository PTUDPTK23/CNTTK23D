using System.Text.Json;
using Conference;
using RabbitMQ.Client;

public sealed class TicketPublisher : IAsyncDisposable
{
    private readonly ConnectionFactory factory = new() { HostName = "localhost" };
    private readonly SemaphoreSlim connectionLock = new(1, 1);
    private IConnection? connection;

    private async Task<IConnection> GetConnectionAsync(CancellationToken token)
    {
        await connectionLock.WaitAsync(token);
        try
        {
            if (connection is { IsOpen: true })
                return connection;

            if (connection is not null)
                await connection.DisposeAsync();

            connection = await factory.CreateConnectionAsync(token);
            return connection;
        }
        finally
        {
            connectionLock.Release();
        }
    }

    public async Task PublishAsync(Ticket ticket, CancellationToken token)
    {
        var broker = await GetConnectionAsync(token);
        var options = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);
        await using var channel = await broker.CreateChannelAsync(options, token);
        await channel.QueueDeclareAsync(
            queue: Ticket.QueueName, durable: true, exclusive: false,
            autoDelete: false, arguments: null, cancellationToken: token);

        var properties = new BasicProperties
        {
            ContentType = "application/json",
            MessageId = ticket.ReceiptId,
            Persistent = true
        };
        await channel.BasicPublishAsync(
            exchange: string.Empty, routingKey: Ticket.QueueName,
            mandatory: true, basicProperties: properties,
            body: JsonSerializer.SerializeToUtf8Bytes(ticket), cancellationToken: token);
    }

    public async ValueTask DisposeAsync()
    {
        if (connection is not null)
            await connection.DisposeAsync();
        connectionLock.Dispose();
    }
}
