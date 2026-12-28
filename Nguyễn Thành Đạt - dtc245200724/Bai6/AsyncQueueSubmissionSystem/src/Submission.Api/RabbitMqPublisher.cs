using System.Globalization;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

public sealed class RabbitMqPublisher(IConfiguration configuration) : IAsyncDisposable
{
    private readonly SemaphoreSlim _gate = new(1);
    private readonly ConnectionFactory _factory = new()
    {
        HostName = configuration["RabbitMQ:HostName"] ?? "127.0.0.1",
        AutomaticRecoveryEnabled = false
    };

    private IConnection? _connection;
    private IChannel? _channel;

    public async Task PublishAsync(GradingJobMessage job, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_channel is not { IsOpen: true } || _connection is not { IsOpen: true })
            {
                await CloseAsync();
                _connection = await _factory.CreateConnectionAsync("Submission.Api", cancellationToken);
                var channel = await _connection.CreateChannelAsync(new CreateChannelOptions(true, true),
                    cancellationToken);
                try
                {
                    await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false,
                        autoDelete: false, cancellationToken: cancellationToken);
                    _channel = channel;
                }
                catch
                {
                    await channel.DisposeAsync();
                    throw;
                }
            }

            var properties = new BasicProperties
            {
                ContentType = "application/json",
                MessageId = job.SubmissionId.ToString(CultureInfo.InvariantCulture),
                Persistent = true
            };

            await _channel.BasicPublishAsync(string.Empty, MessagingNames.GradingQueue, true, properties,
                JsonSerializer.SerializeToUtf8Bytes(job), cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async ValueTask CloseAsync()
    {
        var channel = _channel;
        var connection = _connection;
        _channel = null;
        _connection = null;

        try
        {
            if (channel is not null)
                await channel.DisposeAsync();
        }
        finally
        {
            if (connection is not null)
                await connection.DisposeAsync();
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await CloseAsync();
        }
        finally
        {
            _gate.Dispose();
        }
    }
}
