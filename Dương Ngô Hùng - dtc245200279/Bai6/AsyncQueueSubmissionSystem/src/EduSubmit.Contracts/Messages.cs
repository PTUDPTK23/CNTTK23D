namespace EduSubmit.Contracts;

// Ma nguon 6.10: ten hang doi va bon record cho bon chang duong cua du lieu.
public static class MessagingNames
{
    public const string GradingQueue = "edusubmit.grading.jobs";
}

// May khach -> API (HTTP POST)
public sealed record SubmitAssignmentRequest(
    int AssignmentId,
    string StudentId,
    string AnswerText,
    int Priority = 1);   // BT1: them o CUOI, co mac dinh -> may khach cu van chay

// API -> Worker (RabbitMQ). Tu du: worker cham duoc ma khong goi nguoc API.
public sealed record GradingJobMessage(
    int SubmissionId,
    int AssignmentId,
    string StudentId,
    string AnswerText,
    DateTimeOffset SubmittedAt,
    int Priority = 1);   // BT1: worker cu bo qua truong moi

// API -> may khach (202)
public sealed record SubmissionAcceptedResponse(
    int SubmissionId,
    string Status,
    string StatusUrl);

// API -> may khach (GET 200)
public sealed record SubmissionStatusResponse(
    int SubmissionId,
    string Status);
