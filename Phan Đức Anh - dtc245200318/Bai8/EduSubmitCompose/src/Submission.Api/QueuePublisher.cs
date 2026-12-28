using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

namespace Submission.Api;

public sealed class QueuePublisher(IConfiguration config, ILogger<QueuePublisher> log) : IAsyncDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IConnection? _connection;
    private IChannel? _channel;

    public async Task PublishAsync(GradingJob job, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            if (_channel is not { IsOpen: true })
            {
                await ResetAsync();
                var factory = new ConnectionFactory
                {
                    HostName = config["RabbitMq:HostName"] ?? "localhost",
                    UserName = "guest",
                    Password = "guest",
                    AutomaticRecoveryEnabled = true,
                    NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
                    ClientProvidedName = "Submission.Api-" + StudentInfo.Mssv
                };
                _connection = await factory.CreateConnectionAsync(ct);
                _channel = await _connection.CreateChannelAsync(
                    new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true), ct);
                await _channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false,
                    autoDelete: false, cancellationToken: ct);
            }
            var body = JsonSerializer.SerializeToUtf8Bytes(job);
            var properties = new BasicProperties { ContentType = "application/json", DeliveryMode = DeliveryModes.Persistent };
            await _channel!.BasicPublishAsync("", MessagingNames.GradingQueue, mandatory: true, properties, body, ct);
            log.LogInformation("{Tag} Da dua submission #{Id} vao {Queue}", StudentInfo.Tag, job.SubmissionId, MessagingNames.GradingQueue);
        }
        catch
        {
            await ResetAsync();
            throw;
        }
        finally { _gate.Release(); }
    }

    private async Task ResetAsync()
    {
        if (_channel is not null) { await _channel.DisposeAsync(); _channel = null; }
        if (_connection is not null) { await _connection.DisposeAsync(); _connection = null; }
    }
    public async ValueTask DisposeAsync() { await _gate.WaitAsync(); try { await ResetAsync(); } finally { _gate.Release(); _gate.Dispose(); } }
}
