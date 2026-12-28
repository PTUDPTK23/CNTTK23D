namespace EduSubmit.Contracts;

// Tên hàng đợi và exchange
public static class MessagingNames
{
    // Hàng đợi công việc chấm bài
    public const string GradingQueue =
        "edusubmit.grading.jobs";

    // Exchange phát sự kiện
    public const string SubmissionEventsExchange =
        "edusubmit.submission.events";

    // Routing key sự kiện chấm xong
    public const string SubmissionGradedRoutingKey =
        "submission.graded";

    // Hàng đợi riêng của Notification.Api
    public const string NotificationQueue =
        "edusubmit.notifications.submission-graded";
}

// Dữ liệu yêu cầu nộp bài
public sealed record SubmitAssignmentRequest(
    int AssignmentId,
    string StudentId,
    string AnswerText);

// Job gửi cho Worker
public sealed record GradingJobMessage(
    int SubmissionId,
    int AssignmentId,
    string StudentId,
    string AnswerText,
    DateTimeOffset SubmittedAt);

// Sự kiện phát khi đã chấm bài xong
public sealed record SubmissionGradedEvent(
    int SubmissionId,
    int AssignmentId,
    string StudentId,
    int Score,
    string Status,
    DateTimeOffset GradedAt);

// Phản hồi khi API tiếp nhận bài
public sealed record SubmissionAcceptedResponse(
    int SubmissionId,
    string Status,
    string StatusUrl);

// Phản hồi trạng thái bài nộp
public sealed record SubmissionStatusResponse(
    int SubmissionId,
    string Status);

// Thông báo gửi cho máy khách qua SignalR
public sealed record SubmissionNotification(
    int SubmissionId,
    string StudentId,
    int Score,
    string Status,
    DateTimeOffset GradedAt);
