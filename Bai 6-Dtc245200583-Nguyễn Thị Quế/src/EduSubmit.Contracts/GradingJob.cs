namespace EduSubmit.Contracts;

public static class GradingQueue
{
    public const string Name = "edusubmit.grading.jobs";
}

public sealed record SubmissionRequest(string? AnswerText, int Priority = 1);

public sealed record GradingJob(
    string SubmissionId,
    string AnswerText,
    int Priority,
    DateTimeOffset SubmittedAt);

public sealed record SubmissionAccepted(string SubmissionId, string Status, string StatusUrl);

public sealed record SubmissionStatus(string SubmissionId, string Status, DateTimeOffset SubmittedAt);
