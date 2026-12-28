namespace EduSubmit.Contracts;

public static class MessagingNames
{
    public const string GradingQueue = "edusubmit.grading.jobs.priority";
    public const string NotificationExchange = "edusubmit.notifications";
    public const string NotificationQueue = "edusubmit.notifications.worker";
}

public sealed record SubmitAssignmentRequest(int AssignmentId, string StudentId, string AnswerText, int Priority = 1);
public sealed record GradingJobMessage(Guid SubmissionId, int AssignmentId, string StudentId, string AnswerText, DateTimeOffset SubmittedAt, int Priority);
public sealed record SubmissionAcceptedResponse(Guid SubmissionId, string Status, string StatusUrl);
public sealed record SubmissionStatusResponse(Guid SubmissionId, string Status, int? Score = null, string? GradedBy = null);
public sealed record GradingCompletedMessage(Guid SubmissionId, int AssignmentId, string StudentId, int Score, string WorkerName, DateTimeOffset GradedAt);
