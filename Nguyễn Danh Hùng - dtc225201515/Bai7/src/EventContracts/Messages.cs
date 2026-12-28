namespace EventContracts;

public static class StudentInfo
{
    public const string Mssv = "dtc225201515";
    public static string Tag => $"[{Mssv}]";
    public static string Last4 => Mssv[^4..];
}

public static class EventNames
{
    public const string Exchange = "demo.events";
    public const string SubmissionEventsExchange = "edusubmit.submission.events";
    public const string SubmissionReceived = "submission.received";
    public const string SubmissionGraded = "submission.graded";
    public const string NotificationQueue = "edusubmit.notifications.submission-graded";
    public const string AnalyticsQueue = "edusubmit.analytics.submission-events";
    public const string GradingQueue = "grading.jobs";
}

public sealed record DemoEvent(string EventId, string EventType, string Message, string Version, DateTimeOffset Timestamp);
public sealed record SubmissionReceivedEvent(int SubmissionId, int AssignmentId, string StudentId, DateTimeOffset ReceivedAt, string EventId);
public sealed record SubmissionGradedEvent(int SubmissionId, int AssignmentId, string StudentId, int Score, string Status, DateTimeOffset GradedAt, string EventId);
public sealed record GradingJobMessage(int SubmissionId, int AssignmentId, string StudentId, string AnswerText);
public sealed record SubmitAssignmentRequest(int AssignmentId, string StudentId, string AnswerText);
public sealed record SubmissionAcceptedResponse(int SubmissionId, string Status, string StatusUrl);
public sealed record SubmissionNotification(int SubmissionId, string StudentId, int Score, string Status, DateTimeOffset GradedAt);
