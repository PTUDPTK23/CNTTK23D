// Notification.Api: hai vai trong một tiến trình.
//   (1) BackgroundService nghe RabbitMQ (dịch vụ - dịch vụ)
//   (2) SignalR hub đẩy thông báo tới máy khách (dịch vụ - máy khách)
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

// Chế độ tự khám cho HEALTHCHECK của Docker (image aspnet không có curl).
if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch { return 1; }
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();
builder.Services.AddSingleton<NotificationStore>();
builder.Services.AddSingleton<NotificationLog>();
builder.Services.AddHostedService<RabbitMqGradedEventSubscriber>();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.MapHealthChecks("/health");   // Docker hỏi "còn sống không?"

app.MapGet("/", () => Results.Ok(new
{
    service = "Notification.Api",
    student = StudentInfo.Mssv,
    machine = Environment.MachineName,
    status = "running"
}));

// Đọc lại thông báo đã nhận.
app.MapGet("/api/submissions/{submissionId:int}/notifications", (int submissionId, NotificationStore store) =>
{
    var message = store.Get(submissionId);
    return message is null ? Results.NotFound() : Results.Ok(message);
});

app.MapHub<SubmissionHub>("/hubs/submissions");

app.Run();
return 0;

// Hub nhóm kết nối theo mã bài nộp: WatchSubmission(69701) -> nhóm "submission:69701".
public sealed class SubmissionHub : Hub
{
    public Task WatchSubmission(int submissionId)
    {
        var group = SubmissionGroups.ForSubmission(submissionId);
        Console.WriteLine($"{StudentInfo.Tag} Ket noi {Context.ConnectionId} theo doi {group}");
        return Groups.AddToGroupAsync(Context.ConnectionId, group);
    }
}

public static class SubmissionGroups
{
    public static string ForSubmission(int submissionId) => $"submission:{submissionId}";
}

// Kho trong bộ nhớ (hệ thống thật dùng CSDL hoặc cache dùng chung).
public sealed class NotificationStore
{
    private readonly ConcurrentDictionary<int, SubmissionNotification> _items = new();

    public SubmissionNotification Save(SubmissionGradedEvent gradedEvent) =>
        _items[gradedEvent.SubmissionId] = new SubmissionNotification(
            gradedEvent.SubmissionId,
            gradedEvent.StudentId,
            gradedEvent.Score,
            gradedEvent.Status,
            gradedEvent.GradedAt);

    public SubmissionNotification? Get(int submissionId) => _items.GetValueOrDefault(submissionId);
}

// BT3: kênh thông báo thứ hai - mỗi sự kiện một dòng JSON trong notifications.jsonl.
public sealed class NotificationLog(IConfiguration configuration)
{
    private readonly string _path = configuration["NotificationLog:Path"] ?? "notifications.jsonl";

    public Task AppendAsync(SubmissionNotification notification, CancellationToken cancellationToken) =>
        File.AppendAllTextAsync(_path, JsonSerializer.Serialize(notification) + Environment.NewLine, cancellationToken);
}

// Dịch vụ nền đăng ký nhận sự kiện submission.graded.
public sealed class RabbitMqGradedEventSubscriber(
    IConfiguration configuration,
    NotificationStore store,
    NotificationLog notificationLog,
    IHubContext<SubmissionHub> hubContext,
    ILogger<RabbitMqGradedEventSubscriber> logger) : BackgroundService
{
    private readonly string _hostName = configuration["RabbitMq:HostName"] ?? "localhost";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _hostName,
            ClientProvidedName = $"Notification.Api-{StudentInfo.Mssv}"
        };

        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        // 1. Cùng exchange với worker, ai chạy trước cũng được.
        await channel.ExchangeDeclareAsync(
            exchange: MessagingNames.SubmissionEventsExchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: stoppingToken);

        // 2. Hàng đợi riêng và BỀN: dịch vụ tắt thì sự kiện vẫn nằm chờ (PT2).
        await channel.QueueDeclareAsync(
            queue: MessagingNames.NotificationQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        // 3. Đăng ký đúng routing key submission.graded.
        await channel.QueueBindAsync(
            queue: MessagingNames.NotificationQueue,
            exchange: MessagingNames.SubmissionEventsExchange,
            routingKey: MessagingNames.SubmissionGradedRoutingKey,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            var json = Encoding.UTF8.GetString(eventArgs.Body.Span);
            var gradedEvent = JsonSerializer.Deserialize<SubmissionGradedEvent>(json);

            if (gradedEvent is null)
            {
                await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: false,
                    cancellationToken: stoppingToken);
                return;
            }

            var notification = store.Save(gradedEvent);

            // BT3: ghi tệp lỗi thì loại tin (requeue: false). Trả lại hàng đợi sẽ lỗi lặp vô hạn.
            try
            {
                await notificationLog.AppendAsync(notification, stoppingToken);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogError("{Tag} Ghi notifications.jsonl loi: {Message} -> nack requeue=false",
                    StudentInfo.Tag, ex.Message);
                await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: false,
                    cancellationToken: stoppingToken);
                return;
            }

            // Chỉ nhóm đang theo dõi bài nộp này mới nhận.
            await hubContext.Clients
                .Group(SubmissionGroups.ForSubmission(gradedEvent.SubmissionId))
                .SendAsync("SubmissionGraded", notification, stoppingToken);

            logger.LogInformation(
                "{Tag} Nhan event submission.graded: submission {SubmissionId} score={Score} -> da gui SignalR nhom {Group}",
                StudentInfo.Tag, gradedEvent.SubmissionId, gradedEvent.Score,
                SubmissionGroups.ForSubmission(gradedEvent.SubmissionId));

            // Lưu và đẩy xong mới ack.
            await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
        };

        await channel.BasicConsumeAsync(
            queue: MessagingNames.NotificationQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation("{Tag} Notification.Api dang nghe event {RoutingKey}",
            StudentInfo.Tag, MessagingNames.SubmissionGradedRoutingKey);

        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
    }
}
