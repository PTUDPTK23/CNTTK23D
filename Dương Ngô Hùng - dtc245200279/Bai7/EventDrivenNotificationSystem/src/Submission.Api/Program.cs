// ===== Bài 7 – PI 7.3: Submission.Api (như Bài 6.3, đổi cổng 5200 và mã bài nộp theo MSSV) =====
// API chỉ biết HÀNG ĐỢI CÔNG VIỆC và EXCHANGE sự kiện, KHÔNG biết Notification.Api hay Analytics.Worker tồn tại.
using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();

var app = builder.Build();

app.MapGet("/", () => $"Submission.Api (Bai 7) {StudentInfo.Tag} dang chay.");

// POST: nhận bài -> Processing -> publish job -> 202 Accepted (KHÔNG chờ chấm)
app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request,
    SubmissionStore store,
    RabbitMqPublisher publisher,
    CancellationToken cancellationToken) =>
{
    var submissionId = store.CreateProcessingSubmission();

    var job = new GradingJobMessage(
        submissionId,
        request.AssignmentId,
        request.StudentId,
        request.AnswerText,
        DateTimeOffset.UtcNow);

    await publisher.PublishAsync(job, cancellationToken);
    app.Logger.LogInformation("{Tag} Nhan bai {SubmissionId}, da day job vao hang doi", StudentInfo.Tag, submissionId);

    // 202 = "đã tiếp nhận, kết quả chưa có" (khác 200 = "đây là kết quả")
    return Results.Accepted(
        $"/api/submissions/{submissionId}",
        new SubmissionAcceptedResponse(
            submissionId,
            "Processing",
            $"/api/submissions/{submissionId}"));
});

// GET: vẫn Processing, vì kết quả chấm đi theo SỰ KIỆN tới Notification.Api, không quay về đây
app.MapGet("/api/submissions/{submissionId:int}", (
    int submissionId,
    SubmissionStore store) =>
{
    var status = store.GetStatus(submissionId);

    return status is null
        ? Results.NotFound()
        : Results.Ok(new SubmissionStatusResponse(submissionId, status));
});

app.Run();

// Kho trạng thái trong bộ nhớ (hệ thống thật: CSDL)
public sealed class SubmissionStore
{
    private int _nextSubmissionId = StudentInfo.SubmissionIdBase;   // MSSV ...0279 -> 27901, 27902...
    private readonly ConcurrentDictionary<int, string> _statuses = new();

    public int CreateProcessingSubmission()
    {
        var submissionId = Interlocked.Increment(ref _nextSubmissionId);   // an toàn khi nhiều request cùng lúc
        _statuses[submissionId] = "Processing";
        return submissionId;
    }

    public string? GetStatus(int submissionId) =>
        _statuses.GetValueOrDefault(submissionId);
}

// Bản học tập: mỗi lần gửi mở connection + channel mới cho dễ đọc (hệ thống thật: một connection singleton)
public sealed class RabbitMqPublisher(IConfiguration configuration)
{
    private readonly string _hostName =
        configuration["RabbitMq:HostName"] ?? "localhost";

    public async Task PublishAsync(
        GradingJobMessage job,
        CancellationToken cancellationToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _hostName,
            ClientProvidedName = $"Submission.Api-{StudentInfo.Mssv}"
        };

        await using var connection =
            await factory.CreateConnectionAsync(cancellationToken);
        await using var channel =
            await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: MessagingNames.GradingQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(job));
        var properties = new BasicProperties
        {
            ContentType = "application/json",
            MessageId = job.SubmissionId.ToString(CultureInfo.InvariantCulture),
            Persistent = true
        };

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: MessagingNames.GradingQueue,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);

        // BT1: job đã vào hàng đợi rồi mới báo "đã nhận bài"
        await PublishReceivedEventAsync(channel, job, cancellationToken);
    }

    private static async Task PublishReceivedEventAsync(
        IChannel channel,
        GradingJobMessage job,
        CancellationToken cancellationToken)
    {
        await channel.ExchangeDeclareAsync(
            exchange: MessagingNames.SubmissionEventsExchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        var receivedEvent = new SubmissionReceivedEvent(
            job.SubmissionId,
            job.AssignmentId,
            job.StudentId,
            job.SubmittedAt);

        await channel.BasicPublishAsync(
            exchange: MessagingNames.SubmissionEventsExchange,
            routingKey: MessagingNames.SubmissionReceivedRoutingKey,
            mandatory: false,
            basicProperties: new BasicProperties
            {
                ContentType = "application/json",
                MessageId = job.SubmissionId.ToString(CultureInfo.InvariantCulture),
                Type = nameof(SubmissionReceivedEvent),
                Persistent = true
            },
            body: Encoding.UTF8.GetBytes(JsonSerializer.Serialize(receivedEvent)),
            cancellationToken: cancellationToken);
    }
}
