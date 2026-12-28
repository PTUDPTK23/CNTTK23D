namespace EduSubmit.Contracts;
public static class MessagingNames
{
    public const string GradingQueue = "edusubmit.grading.jobs";
    public const string EventsExchange = "edusubmit.submission.events";
    public const string NotificationQueue = "edusubmit.notifications.submission-graded";
    public const string GradedRoutingKey = "submission.graded";
}
public sealed record SubmitAssignmentRequest(int AssignmentId, string StudentId, string AnswerText);
public sealed record GradingJob(int SubmissionId, int AssignmentId, string StudentId, string AnswerText, DateTimeOffset SubmittedAt);
public sealed record SubmissionGraded(int SubmissionId, int AssignmentId, string StudentId, int Score, string Status, DateTimeOffset GradedAt, string Worker);
public sealed record SubmissionStatus(int SubmissionId, int AssignmentId, string StudentId, string Status, DateTimeOffset SubmittedAt);
