using RabbitMQ.Client;

namespace TaskProcessor;

public class QueueWorker(ILogger<QueueWorker> logger, IConnection connection) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Connected to RabbitMQ (IsOpen: {IsOpen})", connection.IsOpen);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
        }
    }
}
