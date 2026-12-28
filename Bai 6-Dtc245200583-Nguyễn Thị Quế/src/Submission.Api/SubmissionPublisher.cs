using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace Submission.Api;

public sealed class SubmissionPublisher(IConfiguration configuration, ILogger<SubmissionPublisher> logger) : IAsyncDisposable
{
    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private IConnection? _connection;

    public async Task PublishAsync(GradingJob job, CancellationToken cancellationToken)
    {
        try
        {
            var connection = await GetConnectionAsync(cancellationToken);
            await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
            await channel.QueueDeclareAsync(
                GradingQueue.Name,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: cancellationToken);

            var body = JsonSerializer.SerializeToUtf8Bytes(job);
            await channel.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: GradingQueue.Name,
                mandatory: false,
                basicProperties: new BasicProperties
                {
                    ContentType = "application/json",
                    MessageId = job.SubmissionId,
                    Persistent = true
                },
                body: body,
                cancellationToken: cancellationToken);
        }
        catch (Exception ex) when (IsBrokerUnavailable(ex))
        {
            logger.LogError(ex, "RabbitMQ publish failed for submission {SubmissionId}", job.SubmissionId);
            throw new BrokerUnavailableException("RabbitMQ is unavailable.", ex);
        }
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

            var factory = new ConnectionFactory
            {
                HostName = configuration["RabbitMQ:HostName"] ?? "localhost",
                UserName = configuration["RabbitMQ:UserName"] ?? "guest",
                Password = configuration["RabbitMQ:Password"] ?? "guest",
                Port = configuration.GetValue("RabbitMQ:Port", 5672),
                AutomaticRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
            };
            _connection = await factory.CreateConnectionAsync("Submission.Api", cancellationToken);
            return _connection;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    private static bool IsBrokerUnavailable(Exception exception) =>
        exception is BrokerUnreachableException or AlreadyClosedException or IOException;

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }

        _connectionLock.Dispose();
    }
}

public sealed class BrokerUnavailableException(string message, Exception innerException)
    : Exception(message, innerException);
