namespace EduSubmit.Contracts;

public static class MessagingNames
{
    // Hàng đợi công việc chấm bài
    public const string GradingQueue =
        "edusubmit.grading.jobs";

    // Exchange sự kiện
    public const string SubmissionEventsExchange =
        "edusubmit.submission.events";

    // Routing key sự kiện chấm xong
    public const string SubmissionGradedRoutingKey =
        "submission.graded";

    // Hàng đợi riêng của dịch vụ thông báo
    public const string NotificationQueue =
        "edusubmit.notifications.submission-graded";
}

// Thông tin sinh viên gửi bài
public sealed record SubmitAssignmentRequest(
    int AssignmentId,
    string StudentId,
    string AnswerText);

// Thông điệp công việc chấm bài
public sealed record GradingJobMessage(
    int SubmissionId,
    int AssignmentId,
    string StudentId,
    string AnswerText,
    DateTimeOffset SubmittedAt);

// Sự kiện bài nộp đã được chấm xong
public sealed record SubmissionGradedEvent(
    int SubmissionId,
    int AssignmentId,
    string StudentId,
    int Score,
    string Status,
    DateTimeOffset GradedAt);

// Phản hồi khi tiếp nhận bài nộp
public sealed record SubmissionAcceptedResponse(
    int SubmissionId,
    string Status,
    string StatusUrl);

// Trạng thái bài nộp
public sealed record SubmissionStatusResponse(
    int SubmissionId,
    string Status);

// Thông báo kết quả qua SignalR
public sealed record SubmissionNotification(
    int SubmissionId,
    string StudentId,
    int Score,
    string Status,
    DateTimeOffset GradedAt);