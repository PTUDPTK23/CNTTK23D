using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

// ======================================
// CẤU HÌNH DỊCH VỤ
// ======================================

// ---- Bài 8: chế độ tự khám cho HEALTHCHECK của Docker (image aspnet không có curl) ----
if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch { return 1; }
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();

builder.Services.AddSingleton<NotificationStore>();

builder.Services.AddHostedService<RabbitMqGradedEventSubscriber>();
builder.Services.AddHealthChecks();   // Bài 8 – Mã nguồn 8.8

var app = builder.Build();
app.MapHealthChecks("/health");       // Bài 8: Docker hỏi "còn sống không?"

// ======================================
// API KIỂM TRA DỊCH VỤ
// ======================================

app.MapGet("/", () => Results.Ok(new
{
    service = "Notification.Api",
    student = StudentInfo.Mssv,
    machine = Environment.MachineName,
    status = "running"
}));

// ======================================
// API ĐỌC KẾT QUẢ ĐÃ NHẬN
// ======================================

app.MapGet("/api/submissions/{submissionId:int}/notifications", (
    int submissionId,
    NotificationStore store) =>
{
    var message = store.Get(submissionId);

    return message is null
        ? Results.NotFound()
        : Results.Ok(message);
});

// ======================================
// ĐĂNG KÝ SIGNALR HUB
// ======================================

app.MapHub<SubmissionHub>("/hubs/submissions");

app.Run();
return 0;

// ======================================
// SIGNALR HUB
// ======================================

public sealed class SubmissionHub : Hub
{
    // Máy khách gọi WatchSubmission để theo dõi bài nộp
    public Task WatchSubmission(int submissionId)
    {
        Console.WriteLine(
            $"{StudentInfo.Tag} Ket noi {Context.ConnectionId} " +
            $"theo doi {SubmissionGroups.ForSubmission(submissionId)}");

        return Groups.AddToGroupAsync(
            Context.ConnectionId,
            SubmissionGroups.ForSubmission(submissionId));
    }
}

// ======================================
// QUẢN LÝ NHÓM SIGNALR
// ======================================

public static class SubmissionGroups
{
    public static string ForSubmission(int submissionId) =>
        ForSubmission(submissionId.ToString());

    public static string ForSubmission(string submissionId) =>
        $"submission:{submissionId}";
}

// ======================================
// KHO LƯU THÔNG BÁO
// ======================================

public sealed class NotificationStore
{
    private readonly ConcurrentDictionary<int, SubmissionNotification>
        _items = new();

    public void Save(SubmissionGradedEvent gradedEvent)
    {
        _items[gradedEvent.SubmissionId] =
            new SubmissionNotification(
                gradedEvent.SubmissionId,
                gradedEvent.StudentId,
                gradedEvent.Score,
                gradedEvent.Status,
                gradedEvent.GradedAt);
    }

    public SubmissionNotification? Get(int submissionId)
    {
        return _items.GetValueOrDefault(submissionId);
    }
}

// ======================================
// BACKGROUND SERVICE NHẬN SỰ KIỆN
// ======================================

public sealed class RabbitMqGradedEventSubscriber(
    IConfiguration configuration,
    NotificationStore store,
    IHubContext<SubmissionHub> hubContext,
    ILogger<RabbitMqGradedEventSubscriber> logger)
    : BackgroundService
{
    private readonly string _hostName =
        configuration["RabbitMq:HostName"] ?? "localhost";

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        // Kết nối RabbitMQ
        var factory = new ConnectionFactory
        {
            HostName = _hostName,

            ClientProvidedName =
                $"Notification.Api-{StudentInfo.Mssv}"
        };

        await using var connection =
            await factory.CreateConnectionAsync(stoppingToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: stoppingToken);

        // Khai báo exchange
        await channel.ExchangeDeclareAsync(
            exchange: MessagingNames.SubmissionEventsExchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: stoppingToken);

        // Tạo hàng đợi bền vững
        await channel.QueueDeclareAsync(
            queue: MessagingNames.NotificationQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        // Đăng ký nhận sự kiện submission.graded
        await channel.QueueBindAsync(
            queue: MessagingNames.NotificationQueue,
            exchange: MessagingNames.SubmissionEventsExchange,
            routingKey: MessagingNames.SubmissionGradedRoutingKey,
            cancellationToken: stoppingToken);

        // Tạo Consumer
        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            var json = Encoding.UTF8.GetString(
                eventArgs.Body.Span);

            var gradedEvent =
                JsonSerializer.Deserialize<SubmissionGradedEvent>(json);

            if (gradedEvent is null)
            {
                await channel.BasicNackAsync(
                    eventArgs.DeliveryTag,
                    multiple: false,
                    requeue: false,
                    cancellationToken: stoppingToken);

                return;
            }

            // Lưu thông báo
            store.Save(gradedEvent);

            // Chuyển đổi sang DTO dành cho máy khách
            var notification = new SubmissionNotification(
                gradedEvent.SubmissionId,
                gradedEvent.StudentId,
                gradedEvent.Score,
                gradedEvent.Status,
                gradedEvent.GradedAt);

            // Gửi SignalR đến nhóm theo dõi bài nộp
            await hubContext.Clients
                .Group(
                    SubmissionGroups.ForSubmission(
                        gradedEvent.SubmissionId))
                .SendAsync(
                    "SubmissionGraded",
                    notification,
                    stoppingToken);

            logger.LogInformation(
                "{Tag} Nhan event submission.graded: " +
                "submission {SubmissionId} score={Score} " +
                "-> da gui SignalR nhom submission:{SubmissionId}",
                StudentInfo.Tag,
                gradedEvent.SubmissionId,
                gradedEvent.Score,
                gradedEvent.SubmissionId);

            // Lưu và gửi xong mới ACK
            await channel.BasicAckAsync(
                eventArgs.DeliveryTag,
                multiple: false,
                cancellationToken: stoppingToken);
        };

        // Bắt đầu nhận tin
        await channel.BasicConsumeAsync(
            queue: MessagingNames.NotificationQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation(
            "{Tag} Notification.Api dang nghe event {RoutingKey}",
            StudentInfo.Tag,
            MessagingNames.SubmissionGradedRoutingKey);

        await Task.Delay(
            Timeout.InfiniteTimeSpan,
            stoppingToken);
    }
}
