using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

namespace Submission.Api;

public sealed class RabbitMqPublisher(IConfiguration config) : IAsyncDisposable
{
    private readonly ConnectionFactory _factory = new()
    {
        HostName = config["RabbitMq:HostName"] ?? "localhost",
        RequestedConnectionTimeout = TimeSpan.FromSeconds(3),
        // Reconnect on demand after the broker returns.
        AutomaticRecoveryEnabled = false
    };
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IConnection? _connection;

    private async Task<IConnection> GetConnectionAsync(CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            if (_connection is not { IsOpen: true })
            {
                if (_connection != null) await _connection.DisposeAsync();
                _connection = await _factory.CreateConnectionAsync("Submission.Api", ct);
            }
            return _connection;
        }
        finally { _gate.Release(); }
    }

    public async Task PublishAsync(GradingJobMessage job, CancellationToken ct)
    {
        var connection = await GetConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true, true), ct);
        await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true,
            exclusive: false, autoDelete: false, cancellationToken: ct);
        var properties = new BasicProperties
        {
            MessageId = job.SubmissionId.ToString(), Persistent = true, ContentType = "application/json"
        };
        await channel.BasicPublishAsync("", MessagingNames.GradingQueue, true, properties,
            JsonSerializer.SerializeToUtf8Bytes(job), ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection != null) await _connection.DisposeAsync();
        _gate.Dispose();
    }
}
