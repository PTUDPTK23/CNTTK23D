using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using static EduSubmit.Contracts.MessagingNames;
using static EduSubmit.Contracts.StudentInfo;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client.Events;

public sealed class GradedEventSubscriber(IConfiguration config, NotificationStore store,
    IHubContext<SubmissionHub> hub, IHostEnvironment env) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var factory = new ConnectionFactory
        {
            HostName = config["RabbitMQ:HostName"] ?? "localhost",
            ClientProvidedName = $"Notification.Api-{Mssv}"
        };
        await using var connection = await factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        await channel.ExchangeDeclareAsync(SubmissionEventsExchange, ExchangeType.Topic, true, false);
        await channel.QueueDeclareAsync(NotificationQueue, true, false, false);
        await channel.QueueBindAsync(NotificationQueue, SubmissionEventsExchange, SubmissionGradedRoutingKey);
        await channel.BasicQosAsync(0, 1, false);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var ev = JsonSerializer.Deserialize<SubmissionGradedEvent>(ea.Body.Span);
                if (ev is null || ev.SubmissionId < 1 || ev.Status != "Graded" || ev.Score is < 0 or > 10
                    || string.IsNullOrWhiteSpace(ev.StudentId)) throw new JsonException("Sai su kien.");
                if (store.Get(ev.SubmissionId) == null)
                {
                    var item = new SubmissionNotification(ev.SubmissionId, ev.StudentId, ev.Score,
                        ev.Status, ev.GradedAt);
                    var path = Path.Combine(env.ContentRootPath, "notifications.jsonl");
                    await File.AppendAllTextAsync(path, JsonSerializer.Serialize(ev) + Environment.NewLine, ct);
                    store.Save(item);
                    var group = SubmissionHub.GroupName(ev.SubmissionId);
                    await hub.Clients.Group(group).SendAsync("SubmissionGraded", item, ct);
                    Log($"Nhan {ea.RoutingKey} {ev.SubmissionId} score={ev.Score} -> SignalR {group}");
                }
                else Log($"Bo qua trung lap {ev.SubmissionId}");
                await channel.BasicAckAsync(ea.DeliveryTag, false, ct);
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                Log($"{ex.GetType().Name}: nack requeue=false");
                await channel.BasicNackAsync(ea.DeliveryTag, false, false, ct);
            }
        };
        await channel.BasicConsumeAsync(NotificationQueue, false, consumer, ct);
        Log($"Notification.Api dang nghe {NotificationQueue}");
        await Task.Delay(Timeout.Infinite, ct);
    }
}
