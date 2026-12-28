namespace EduSubmit.Contracts;
public sealed record SubmissionJob(long SubmissionId, int AssignmentId, string StudentId, string AnswerText);
public sealed record GradedEvent(long SubmissionId, int Score, string Feedback, string StudentId, DateTimeOffset GradedAt);
public sealed record SubmissionRequest(int AssignmentId, string StudentId, string AnswerText);
