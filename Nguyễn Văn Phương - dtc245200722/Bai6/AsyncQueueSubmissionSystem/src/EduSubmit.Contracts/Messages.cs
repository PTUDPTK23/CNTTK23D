namespace EduSubmit.Contracts;

// Diem hen duy nhat giua API va worker: ten hang doi + hop dong thong diep
public static class MessagingNames
{
    public const string GradingQueue = "edusubmit.grading.jobs";
}

// May khach -> API (HTTP POST)
// BT1: Priority them o CUOI, co mac dinh 1 -> may khach cu khong gui van chay
public sealed record SubmitAssignmentRequest(
    int AssignmentId, string StudentId, string AnswerText, int Priority = 1);

// API -> Worker (RabbitMQ). Tu du: worker cham duoc ma khong goi nguoc API.
public sealed record GradingJobMessage(
    int SubmissionId, int AssignmentId, string StudentId,
    string AnswerText, DateTimeOffset SubmittedAt, int Priority = 1);

// API -> may khach (202)
public sealed record SubmissionAcceptedResponse(
    int SubmissionId, string Status, string StatusUrl);

// API -> may khach (GET 200)
public sealed record SubmissionStatusResponse(
    int SubmissionId, string Status);
