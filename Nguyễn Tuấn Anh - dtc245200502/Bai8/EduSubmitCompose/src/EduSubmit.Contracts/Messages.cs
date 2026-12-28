namespace EduSubmit.Contracts;

public static class RabbitMqNames
{
    public const string GradingJobsQueue = "edusubmit.grading.jobs";
    public const string SubmissionEventsExchange = "edusubmit.submission.events";
    public const string SubmissionGradedRoutingKey = "submission.graded";
    public const string NotificationGradedQueue = "edusubmit.notifications.submission-graded";

    // BT4: Hang doi rieng cho Analytics.Worker (bind vao cung exchange edusubmit.submission.events)
    public const string AnalyticsGradedQueue = "edusubmit.analytics.submission-graded";
}

public sealed record CreateSubmissionRequest(
    int AssignmentId,
    string StudentId,
    string AnswerText);

public sealed record SubmissionRecord(
    int SubmissionId,
    int AssignmentId,
    string StudentId,
    string AnswerText,
    string Status,
    DateTimeOffset SubmittedAt);

public sealed record GradeSubmissionJob(
    int SubmissionId,
    int AssignmentId,
    string StudentId,
    string AnswerText,
    DateTimeOffset SubmittedAt);

public sealed record SubmissionGradedEvent(
    Guid EventId,
    int SubmissionId,
    int AssignmentId,
    string StudentId,
    int Score,
    string Status,
    string Feedback,
    DateTimeOffset GradedAt);
