namespace EduSubmit.Contracts;

public sealed record SubmitAssignmentRequest
{
    public int AssignmentId { get; init; }
    public string? StudentId { get; init; }
    public string? AnswerText { get; init; }
    public int Priority { get; init; } = 1;
}

public sealed record GradingJobMessage(
    int SubmissionId,
    int AssignmentId,
    string StudentId,
    string AnswerText,
    DateTimeOffset SubmittedAt,
    int Priority = 1);

public sealed record GradeResultRequest(
    int Score,
    string GradedBy,
    DateTimeOffset GradedAt);

public sealed record SubmissionStatus(
    int SubmissionId,
    int AssignmentId,
    string StudentId,
    int Priority,
    string Status,
    DateTimeOffset SubmittedAt,
    int? Score = null,
    string? GradedBy = null,
    DateTimeOffset? GradedAt = null);
