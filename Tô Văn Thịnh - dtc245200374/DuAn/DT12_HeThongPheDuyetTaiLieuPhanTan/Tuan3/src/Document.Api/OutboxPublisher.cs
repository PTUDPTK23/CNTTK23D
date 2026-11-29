using RabbitMQ.Client;
using System.Text.Json;
sealed class OutboxPublisher(DocumentStore store, IConfiguration config, ILogger<OutboxPublisher> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var factory = new ConnectionFactory { Uri = new Uri(config["RabbitMq:Uri"]!), AutomaticRecoveryEnabled = false };
                await using var connection = await factory.CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(
                    new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true), stoppingToken);
                var queue = config["RabbitMq:Queue"]!;
                await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
                while (!stoppingToken.IsCancellationRequested)
                {
                    foreach (var evt in store.Pending())
                    {
                        var props = new BasicProperties { Persistent = true, ContentType = "application/json", MessageId = evt.EventId.ToString() };
                        await channel.BasicPublishAsync("", queue, mandatory: true, basicProperties: props,
                            body: JsonSerializer.SerializeToUtf8Bytes(evt), cancellationToken: stoppingToken);
                        store.MarkSent(evt.EventId); // Chỉ đánh dấu sau publisher confirm.
                    }
                    await Task.Delay(500, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                log.LogWarning("RabbitMQ chưa sẵn sàng: {Message}. Outbox được giữ lại.", ex.Message);
                try { await Task.Delay(2000, stoppingToken); } catch (OperationCanceledException) { break; }
            }
        }
    }
}
