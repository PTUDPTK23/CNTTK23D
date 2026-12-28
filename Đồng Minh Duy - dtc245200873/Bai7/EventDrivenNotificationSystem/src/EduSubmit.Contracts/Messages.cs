namespace EduSubmit.Contracts;

public static class MessagingNames
{
    public const string GradingQueue = "edusubmit.grading.jobs";
    public const string SubmissionEventsExchange = "edusubmit.submission.events";
    public const string SubmissionGradedRoutingKey = "submission.graded";
    public const string NotificationQueue = "edusubmit.notifications.submission-graded";
}

public sealed record GradingJobMessage(int SubmissionId, int AssignmentId, string StudentId, string AnswerText);
public sealed record SubmissionGradedEvent(int SubmissionId, int AssignmentId, string StudentId, int Score, string Status, DateTimeOffset GradedAt);
public sealed record SubmissionNotification(int SubmissionId, string StudentId, int Score, string Status, DateTimeOffset GradedAt);
public sealed record CreateSubmissionRequest(int AssignmentId, string StudentId, string AnswerText);
public sealed record SubmissionAcceptedResponse(int SubmissionId, string Status);
