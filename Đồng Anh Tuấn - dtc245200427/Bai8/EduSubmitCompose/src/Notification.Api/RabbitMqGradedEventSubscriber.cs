using System.Text.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

public sealed class RabbitMqGradedEventSubscriber : BackgroundService
{
    private readonly IHubContext<SubmissionHub> _hub;
    private readonly NotificationStore _store;
    private readonly ILogger<RabbitMqGradedEventSubscriber> _logger;

    public RabbitMqGradedEventSubscriber(IHubContext<SubmissionHub> hub, NotificationStore store, ILogger<RabbitMqGradedEventSubscriber> logger)
    {
        _hub = hub;
        _store = store;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost" };
        await using var connection = await factory.CreateConnectionAsync($"Notification.Api-{StudentInfo.Mssv}", stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(MessagingNames.NotificationQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
        await channel.QueueBindAsync(MessagingNames.NotificationQueue, MessagingNames.SubmissionEventsExchange, MessagingNames.SubmissionGradedRoutingKey, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                var graded = JsonSerializer.Deserialize<SubmissionGradedEvent>(delivery.Body.Span);
                if (graded is null)
                {
                    await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                    return;
                }
                var notification = new SubmissionNotification(graded.StudentId, graded.SubmissionId, graded.Score, graded.Status, graded.GradedAt);
                _store.Save(notification);
                await _hub.Clients.Group(SubmissionGroups.ForSubmission(graded.SubmissionId))
                    .SendAsync("SubmissionGraded", notification, stoppingToken);
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                _logger.LogInformation("{Tag} Nhan event submission.graded: submission {SubmissionId} score={Score} -> da gui SignalR nhom {Group}", StudentInfo.Tag, graded.SubmissionId, graded.Score, SubmissionGroups.ForSubmission(graded.SubmissionId));
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Khong xu ly duoc graded event; requeue delivery");
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true, cancellationToken: stoppingToken);
            }
        };
        await channel.BasicConsumeAsync(MessagingNames.NotificationQueue, autoAck: false, consumer, stoppingToken);
        _logger.LogInformation("Notification.Api dang nghe event {RoutingKey} qua queue {Queue}", MessagingNames.SubmissionGradedRoutingKey, MessagingNames.NotificationQueue);
        try { await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken); }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
