namespace EduSubmit.Contracts;

// Tên hàng đợi RabbitMQ dùng chung.
public static class MessagingNames
{
    public const string GradingQueue = "edusubmit.grading.jobs";
}

// Máy khách gửi yêu cầu nộp bài qua HTTP POST.
public sealed record SubmitAssignmentRequest(
    int AssignmentId,
    string StudentId,
    string AnswerText);

// API đóng gói công việc gửi đến RabbitMQ.
public sealed record GradingJobMessage(
    int SubmissionId,
    int AssignmentId,
    string StudentId,
    string AnswerText,
    DateTimeOffset SubmittedAt);

// API trả về sau khi nhận bài thành công.
public sealed record SubmissionAcceptedResponse(
    int SubmissionId,
    string Status,
    string StatusUrl);

// API trả về khi máy khách hỏi trạng thái bài nộp.
public sealed record SubmissionStatusResponse(
    int SubmissionId,
    string Status);