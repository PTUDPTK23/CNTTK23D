using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);

// Đăng ký dịch vụ
builder.Services.AddSignalR();
builder.Services.AddSingleton<NotificationStore>();
builder.Services.AddHostedService<RabbitMqGradedEventSubscriber>();

var app = builder.Build();

// Kiểm tra trạng thái API
app.MapGet("/", () => Results.Ok(new
{
    service = "Notification.Api",
    student = StudentInfo.Mssv,
    status = "running"
}));

// Đọc thông báo kết quả chấm bài
app.MapGet("/api/submissions/{submissionId:int}/notifications", (
    int submissionId,
    NotificationStore store) =>
{
    var message = store.Get(submissionId);

    return message is null
        ? Results.NotFound()
        : Results.Ok(message);
});

// Khai báo SignalR Hub
app.MapHub<SubmissionHub>("/hubs/submissions");

app.Run();

// SignalR Hub
public sealed class SubmissionHub : Hub
{
    public Task WatchSubmission(int submissionId)
    {
        Console.WriteLine(
            $"{StudentInfo.Tag} Ket noi {Context.ConnectionId} theo doi {SubmissionGroups.ForSubmission(submissionId)}");

        return Groups.AddToGroupAsync(
            Context.ConnectionId,
            SubmissionGroups.ForSubmission(submissionId));
    }
}

// Đặt tên nhóm theo mã bài nộp
public static class SubmissionGroups
{
    public static string ForSubmission(int submissionId) =>
        ForSubmission(submissionId.ToString());

    public static string ForSubmission(string submissionId) =>
        $"submission:{submissionId}";
}

// Kho lưu trữ thông báo trong RAM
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

    public SubmissionNotification? Get(int submissionId) =>
        _items.GetValueOrDefault(submissionId);
}

// Dịch vụ nền nhận sự kiện từ RabbitMQ
public sealed class RabbitMqGradedEventSubscriber(
    IConfiguration configuration,
    NotificationStore store,
    IHubContext<SubmissionHub> hubContext,
    ILogger<RabbitMqGradedEventSubscriber> logger) : BackgroundService
{
    private readonly string _hostName =
        configuration["RabbitMq:HostName"] ?? "localhost";

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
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

        // Khai báo hàng đợi
        await channel.QueueDeclareAsync(
            queue: MessagingNames.NotificationQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        // Liên kết queue với exchange
        await channel.QueueBindAsync(
            queue: MessagingNames.NotificationQueue,
            exchange: MessagingNames.SubmissionEventsExchange,
            routingKey: MessagingNames.SubmissionGradedRoutingKey,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            var json = Encoding.UTF8.GetString(
                eventArgs.Body.Span);

            var gradedEvent =
                JsonSerializer.Deserialize<SubmissionGradedEvent>(
                    json);

            if (gradedEvent is null)
            {
                await channel.BasicNackAsync(
                    eventArgs.DeliveryTag,
                    multiple: false,
                    requeue: false,
                    cancellationToken: stoppingToken);

                return;
            }

            // Lưu kết quả chấm bài
            store.Save(gradedEvent);

            // Tạo thông báo
            var notification = new SubmissionNotification(
                gradedEvent.SubmissionId,
                gradedEvent.StudentId,
                gradedEvent.Score,
                gradedEvent.Status,
                gradedEvent.GradedAt);

            // Gửi kết quả qua SignalR
            await hubContext.Clients
                .Group(
                    SubmissionGroups.ForSubmission(
                        gradedEvent.SubmissionId))
                .SendAsync(
                    "SubmissionGraded",
                    notification,
                    stoppingToken);

            logger.LogInformation(
                "{Tag} Nhan event submission.graded: submission {SubmissionId} score={Score} -> da gui SignalR nhom submission:{SubmissionId}",
                StudentInfo.Tag,
                gradedEvent.SubmissionId,
                gradedEvent.Score,
                gradedEvent.SubmissionId);

            // Xác nhận đã xử lý thành công
            await channel.BasicAckAsync(
                eventArgs.DeliveryTag,
                multiple: false,
                cancellationToken: stoppingToken);
        };

        // Bắt đầu nhận sự kiện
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