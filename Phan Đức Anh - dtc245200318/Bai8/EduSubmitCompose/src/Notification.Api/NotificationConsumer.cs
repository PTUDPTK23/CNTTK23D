using System.Collections.Concurrent;
using System.Text.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Notification.Api;

public sealed class NotificationStore
{
    private readonly ConcurrentDictionary<int, SubmissionGraded> _items = new();
    public void Add(SubmissionGraded message) => _items[message.SubmissionId] = message;
    public SubmissionGraded? Find(int id) => _items.GetValueOrDefault(id);
}

public sealed class NotificationConsumer(IConfiguration config, NotificationStore store,
    IHubContext<NotificationHub> hub, ILogger<NotificationConsumer> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = config["RabbitMq:HostName"] ?? "localhost",
            UserName = "guest",
            Password = "guest",
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
            ClientProvidedName = "Notification.Api-" + StudentInfo.Mssv
        };
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await factory.CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
                await channel.ExchangeDeclareAsync(MessagingNames.EventsExchange, ExchangeType.Topic,
                    durable: true, cancellationToken: stoppingToken);
                await channel.QueueDeclareAsync(MessagingNames.NotificationQueue, durable: true, exclusive: false,
                    autoDelete: false, cancellationToken: stoppingToken);
                await channel.QueueBindAsync(MessagingNames.NotificationQueue, MessagingNames.EventsExchange,
                    MessagingNames.GradedRoutingKey, cancellationToken: stoppingToken);
                await channel.BasicQosAsync(0, 1, false, stoppingToken);
                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, ea) =>
                {
                    try
                    {
                        var message = JsonSerializer.Deserialize<SubmissionGraded>(ea.Body.Span);
                        if (message is not null)
                        {
                            store.Add(message);
                            await hub.Clients.All.SendAsync("SubmissionGraded", message, stoppingToken);
                            log.LogInformation("{Tag} Phat thong bao submission #{Id} score={Score}",
                                StudentInfo.Tag, message.SubmissionId, message.Score);
                        }
                        await channel.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        log.LogError(ex, "{Tag} Loi doc graded event", StudentInfo.Tag);
                        await channel.BasicNackAsync(ea.DeliveryTag, false, false, stoppingToken);
                    }
                };
                await channel.BasicConsumeAsync(MessagingNames.NotificationQueue, autoAck: false, consumer, stoppingToken);
                log.LogInformation("{Tag} Notification.Api dang nghe {Queue}", StudentInfo.Tag, MessagingNames.NotificationQueue);
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                log.LogWarning(ex, "{Tag} Chua ket noi duoc RabbitMQ; thu lai sau 5 giay", StudentInfo.Tag);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
