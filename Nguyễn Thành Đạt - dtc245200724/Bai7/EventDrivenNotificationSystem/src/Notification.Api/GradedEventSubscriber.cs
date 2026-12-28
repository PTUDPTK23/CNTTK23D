using System.Collections.Concurrent;
using Bai7.Common;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

public sealed class NotificationStore
{
    private readonly ConcurrentDictionary<int, SubmissionNotification> _notifications = new();
    internal void Save(SubmissionNotification notification) => _notifications[notification.SubmissionId] = notification;
    public SubmissionNotification? Get(int id) => _notifications.GetValueOrDefault(id);
}

internal sealed class GradedEventSubscriber(NotificationStore store, IHubContext<SubmissionHub> hub,
    ILogger<GradedEventSubscriber> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var connection = await Broker.ConnectAsync("Notification.Api", stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await Broker.BindAsync(channel, MessagingNames.SubmissionEventsExchange, MessagingNames.NotificationQueue,
            MessagingNames.SubmissionGradedRoutingKey, stoppingToken);
        await channel.BasicQosAsync(0, 1, global: false, stoppingToken);

        var completed = new HashSet<Guid>();
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            var evt = Broker.Read<SubmissionGradedEvent>(delivery.Body);
            if (evt is null || evt.EventId == Guid.Empty || evt.SubmissionId < 1 || evt.Status != "Graded")
            {
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
                return;
            }

            if (!completed.Contains(evt.EventId))
            {
                var notification = new SubmissionNotification(evt.SubmissionId, evt.StudentId, evt.Score,
                    evt.Status, evt.GradedAt);
                try
                {
                    store.Save(notification);
                    await hub.Clients.Group(SubmissionHub.GroupName(evt.SubmissionId))
                        .SendAsync("SubmissionGraded", notification, stoppingToken);
                    completed.Add(evt.EventId);
                    logger.LogInformation("{Student} Nhan event {Key}: submission {Id} score={Score} -> SignalR",
                        StudentInfo.Tag, delivery.RoutingKey, evt.SubmissionId, evt.Score);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception error)
                {
                    logger.LogError(error, "Loi gui SignalR cho {Id}", evt.SubmissionId);
                    await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true);
                    return;
                }
            }

            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        };

        await channel.BasicConsumeAsync(MessagingNames.NotificationQueue, autoAck: false, consumer: consumer,
            cancellationToken: stoppingToken);
        logger.LogInformation("{Student} Notification.Api dang nghe {Queue}", StudentInfo.Tag, MessagingNames.NotificationQueue);

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}
