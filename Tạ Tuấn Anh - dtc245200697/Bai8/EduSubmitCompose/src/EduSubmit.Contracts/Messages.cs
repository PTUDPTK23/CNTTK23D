// Hợp đồng dùng chung: tên kênh, JOB chấm bài (Bài 6) và SỰ KIỆN chấm xong (Bài 7).
namespace EduSubmit.Contracts;

public static class MessagingNames
{
    // Hàng đợi CÔNG VIỆC: một job đến đúng một worker.
    public const string GradingQueue = "edusubmit.grading.jobs";

    // Exchange SỰ KIỆN: một sự kiện được chép tới mọi hàng đợi đã bind.
    public const string SubmissionEventsExchange = "edusubmit.submission.events";
    public const string SubmissionGradedRoutingKey = "submission.graded";

    public const string SubmissionReceivedRoutingKey = "submission.received";   // BT1

    // Hàng đợi RIÊNG của dịch vụ thông báo.
    public const string NotificationQueue = "edusubmit.notifications.submission-graded";

    // BT1: hàng đợi RIÊNG của dịch vụ thống kê.
    public const string AnalyticsQueue = "edusubmit.analytics.submission-events";
}

public sealed record SubmitAssignmentRequest(
    int AssignmentId,
    string StudentId,
    string AnswerText);

// Mệnh lệnh: "hãy chấm bài này".
public sealed record GradingJobMessage(
    int SubmissionId,
    int AssignmentId,
    string StudentId,
    string AnswerText,
    DateTimeOffset SubmittedAt);

// BT1 - sự kiện: "bài X đã được nhận".
public sealed record SubmissionReceivedEvent(
    int SubmissionId,
    int AssignmentId,
    string StudentId,
    DateTimeOffset ReceivedAt);

// Sự kiện: "bài X đã chấm xong". Mang đủ dữ liệu để bên nhận không phải hỏi lại.
public sealed record SubmissionGradedEvent(
    int SubmissionId,
    int AssignmentId,
    string StudentId,
    int Score,
    string Status,
    DateTimeOffset GradedAt);

public sealed record SubmissionAcceptedResponse(
    int SubmissionId,
    string Status,
    string StatusUrl);

public sealed record SubmissionStatusResponse(
    int SubmissionId,
    string Status);

// Bản tin Notification.Api đẩy xuống máy khách qua SignalR.
public sealed record SubmissionNotification(
    int SubmissionId,
    string StudentId,
    int Score,
    string Status,
    DateTimeOffset GradedAt);
