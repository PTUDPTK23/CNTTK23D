// Submission.Api: giữ như Bài 6, chỉ đổi cổng 5200 và mã bài nộp theo MSSV.
// API chỉ biết hàng đợi công việc, không biết Notification.Api tồn tại.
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

// Nhận bài -> Processing -> đẩy job -> 202 (không chờ chấm).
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
    app.Logger.LogInformation("{Tag} Nhan bai {SubmissionId}, da day job vao hang doi",
        StudentInfo.Tag, submissionId);

    var statusUrl = $"/api/submissions/{submissionId}";
    return Results.Accepted(statusUrl,
        new SubmissionAcceptedResponse(submissionId, "Processing", statusUrl));
});

// Luôn là Processing: kết quả đi theo sự kiện tới Notification.Api, không quay về đây.
app.MapGet("/api/submissions/{submissionId:int}", (int submissionId, SubmissionStore store) =>
{
    var status = store.GetStatus(submissionId);
    return status is null
        ? Results.NotFound()
        : Results.Ok(new SubmissionStatusResponse(submissionId, status));
});

app.Run();

// Kho trạng thái trong bộ nhớ (hệ thống thật dùng CSDL).
public sealed class SubmissionStore
{
    private int _nextSubmissionId = StudentInfo.SubmissionIdBase;   // 69700 -> bài đầu tiên 69701
    private readonly ConcurrentDictionary<int, string> _statuses = new();

    public int CreateProcessingSubmission()
    {
        var submissionId = Interlocked.Increment(ref _nextSubmissionId);   // an toàn khi nhiều request
        _statuses[submissionId] = "Processing";
        return submissionId;
    }

    public string? GetStatus(int submissionId) => _statuses.GetValueOrDefault(submissionId);
}

// Bản học tập: mỗi lần gửi mở kết nối mới cho dễ đọc; hệ thống thật dùng một kết nối singleton.
public sealed class RabbitMqPublisher(IConfiguration configuration)
{
    private readonly string _hostName = configuration["RabbitMq:HostName"] ?? "localhost";

    public async Task PublishAsync(GradingJobMessage job, CancellationToken cancellationToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _hostName,
            ClientProvidedName = $"Submission.Api-{StudentInfo.Mssv}"
        };

        await using var connection = await factory.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: MessagingNames.GradingQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        // Job gửi thẳng vào hàng đợi qua exchange mặc định, như Bài 6.
        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: MessagingNames.GradingQueue,
            mandatory: false,
            basicProperties: CreateProperties(job.SubmissionId, nameof(GradingJobMessage)),
            body: Encoding.UTF8.GetBytes(JsonSerializer.Serialize(job)),
            cancellationToken: cancellationToken);
    }

    private static BasicProperties CreateProperties(int submissionId, string type) => new()
    {
        ContentType = "application/json",
        MessageId = submissionId.ToString(CultureInfo.InvariantCulture),
        Type = type,
        Persistent = true
    };
}
