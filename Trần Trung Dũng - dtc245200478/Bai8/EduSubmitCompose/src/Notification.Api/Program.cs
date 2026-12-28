using System.Collections.Concurrent;
using System.Text.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

if (args.Contains("--health")) { Environment.ExitCode = await HealthProbe.RunAsync(); return; }

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<NotificationStore>();
builder.Services.AddSignalR();
builder.Services.AddHostedService<RabbitMqGradedEventSubscriber>();
builder.Services.AddHealthChecks();
var app = builder.Build();
app.MapHealthChecks("/health");

app.MapGet("/", () => Results.Ok(new
{
    service = "Notification.Api", student = StudentInfo.Mssv, machine = Environment.MachineName, status = "running"
}));
app.MapGet("/api/submissions/{submissionId:int}/notifications",
    (int submissionId, NotificationStore store) =>
        store.Get(submissionId) is { } item ? Results.Ok(item) : Results.NotFound());
app.MapHub<SubmissionHub>("/hubs/submissions");
app.Lifetime.ApplicationStarted.Register(() => StudentInfo.Log($"Notification.Api: {string.Join(", ", app.Urls)}"));
app.Run();

public sealed class SubmissionHub : Hub
{
    public static string GroupName(int id) => $"submission:{id}";

    public async Task WatchSubmission(int submissionId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(submissionId));
        StudentInfo.Log($"Dang theo doi {GroupName(submissionId)}");
    }
}

public sealed class NotificationStore
{
    private readonly ConcurrentDictionary<int, SubmissionNotification> _items = new();
    public void Save(SubmissionNotification item) => _items[item.SubmissionId] = item;
    public SubmissionNotification? Get(int id) => _items.GetValueOrDefault(id);
}

public sealed class RabbitMqGradedEventSubscriber(
    IConfiguration config, NotificationStore store, IHubContext<SubmissionHub> hub) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var factory = new ConnectionFactory
        {
            HostName = config["RabbitMq:HostName"] ?? "localhost",
            ClientProvidedName = $"Notification.Api-{StudentInfo.Mssv}"
        };
        await using var connection = await factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange,
            ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: ct);
        await channel.QueueDeclareAsync(MessagingNames.NotificationQueue,
            durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
        await channel.QueueBindAsync(MessagingNames.NotificationQueue, MessagingNames.SubmissionEventsExchange,
            MessagingNames.SubmissionGradedRoutingKey, cancellationToken: ct);
        await channel.BasicQosAsync(0, prefetchCount: 1, global: false, cancellationToken: ct);

        // Một consumer xử lý tuần tự. Chỉ ghi nhận MessageId sau khi đã gửi thành công.
        var processed = new HashSet<string>();
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            var id = delivery.BasicProperties.MessageId;
            if (id != null && processed.Contains(id))
            {
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: ct);
                return;
            }

            try
            {
                var evt = JsonSerializer.Deserialize<SubmissionGradedEvent>(delivery.Body.Span);
                if (evt is null || evt.SubmissionId <= 0 || evt.Status != "Graded")
                    throw new JsonException("Su kien cham bai khong hop le");

                var item = new SubmissionNotification(evt.SubmissionId, evt.StudentId,
                    evt.Score, evt.Status, evt.GradedAt);
                // BT3. Lỗi ghi tệp đi vào nhánh nack bên dưới, không đưa lại vào queue.
                await File.AppendAllTextAsync("notifications.jsonl",
                    JsonSerializer.Serialize(evt) + Environment.NewLine, ct);
                store.Save(item);
                StudentInfo.Log($"Nhan {delivery.RoutingKey}: {item.SubmissionId}, score={item.Score}");
                var group = SubmissionHub.GroupName(item.SubmissionId);
                await hub.Clients.Group(group).SendAsync("SubmissionGraded", item, ct);
                StudentInfo.Log($"Da gui SignalR -> {group}");
                if (id != null) processed.Add(id);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                StudentInfo.Log($"Tu choi su kien: {ex.Message}");
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken: ct);
                return;
            }

            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: ct);
        };

        await channel.BasicConsumeAsync(MessagingNames.NotificationQueue,
            autoAck: false, consumer: consumer, cancellationToken: ct);
        StudentInfo.Log($"Notification.Api dang nghe {MessagingNames.SubmissionGradedRoutingKey}");
        await Task.Delay(Timeout.InfiniteTimeSpan, ct);
    }
}
