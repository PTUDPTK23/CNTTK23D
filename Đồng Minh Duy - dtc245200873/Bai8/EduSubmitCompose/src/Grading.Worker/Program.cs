using Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text.Json;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();
await builder.Build().RunAsync();

sealed class Worker(ILogger<Worker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var connectedOnce = false;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var factory = new ConnectionFactory
                {
                    HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "rabbitmq",
                    UserName = "guest",
                    Password = "guest",
                    AutomaticRecoveryEnabled = true,
                    NetworkRecoveryInterval = TimeSpan.FromSeconds(2)
                };
                await using var connection = await factory.CreateConnectionAsync(ct);
                connectedOnce = true;
                await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
                await channel.QueueDeclareAsync("edusubmit.grading.jobs", durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
                await channel.QueueDeclareAsync("edusubmit.notifications", durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
                await channel.BasicQosAsync(0, 1, false, ct);
                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, e) =>
                {
                    var item = JsonSerializer.Deserialize<SubmissionMessage>(e.Body.Span);
                    if (item != null)
                    {
                        await Task.Delay(500, ct);
                        var result = new GradedMessage(item.SubmissionId, item.StudentId, 8);
                        await channel.BasicPublishAsync("", "edusubmit.notifications", JsonSerializer.SerializeToUtf8Bytes(result), ct);
                        log.LogInformation("{Tag} Da cham submission {Id}: score=8", StudentInfo.Tag, item.SubmissionId);
                    }
                    await channel.BasicAckAsync(e.DeliveryTag, false, ct);
                };
                await channel.BasicConsumeAsync("edusubmit.grading.jobs", false, consumer, ct);
                await Task.Delay(Timeout.Infinite, ct);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception error)
            {
                if (!connectedOnce)
                {
                    log.LogCritical("{Tag} Ket noi RabbitMQ lan dau that bai; worker thoat.", StudentInfo.Tag);
                    Environment.Exit(139);
                }
                log.LogWarning("{Tag} RabbitMQ reconnect: {Message}", StudentInfo.Tag, error.Message);
                await Task.Delay(2000, ct);
            }
        }
    }
}
