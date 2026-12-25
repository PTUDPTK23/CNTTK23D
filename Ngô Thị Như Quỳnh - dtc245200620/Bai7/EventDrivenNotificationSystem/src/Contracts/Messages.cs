namespace EduSubmit.Contracts;

public static class MessagingNames
{
    public const string GradingQueue = "edusubmit.grading.jobs";
    public const string Exchange = "edusubmit.submission.events";
    public const string GradedKey = "submission.graded";
    public const string NotificationQueue = "edusubmit.notifications.submission-graded";
    public static string Group(int id) => $"submission:{id}";
}

public record SubmissionRequest(int AssignmentId, string? StudentId, string? AnswerText);
public record GradingJob(int SubmissionId, int AssignmentId, string StudentId, string AnswerText);
public record SubmissionGraded(int SubmissionId, int AssignmentId, string StudentId,
    int Score, string Status, DateTimeOffset GradedAt);
