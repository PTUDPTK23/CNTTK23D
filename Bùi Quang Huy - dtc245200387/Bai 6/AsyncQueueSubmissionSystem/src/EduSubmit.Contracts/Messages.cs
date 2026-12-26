namespace EduSubmit.Contracts;

public static class MessagingNames
{
    public const string GradingQueue = "edusubmit.grading.jobs";
    public const int DefaultPriority = 1;
    public const int MaxPriority = 3;
}

public sealed record SubmitAssignmentRequest(
    int AssignmentId, string StudentId, string AnswerText,
    int Priority = MessagingNames.DefaultPriority);

public sealed record GradingJobMessage(
    int SubmissionId, int AssignmentId, string StudentId,
    string AnswerText, DateTimeOffset SubmittedAt,
    int Priority = MessagingNames.DefaultPriority);

public sealed record SubmissionAcceptedResponse(
    int SubmissionId, string Status, string StatusUrl);

public sealed record SubmissionStatusResponse(
    int SubmissionId, string Status);
