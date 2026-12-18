using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace TaskProcessor;

public sealed class QueueWorker(
    IConnection connection,
    ILogger<QueueWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "RabbitMQ connection ready: {IsOpen}. Worker host is running; consumer is added in step 6.",
            connection.IsOpen);

        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
    }
}
