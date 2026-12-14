namespace Submission.GrpcApi;

public sealed record SubmitAssignmentRequest(int AssignmentId, string? StudentId, string? AnswerText);

public sealed record GradeRequest(
    int AssignmentId,
    string? StudentId,
    string? AnswerText,
    int? SubmissionId = null);

public sealed record SubmissionResult(int SubmissionId, int Score, string Feedback, string Grader);

public sealed class SubmissionIdSequence
{
    private int _lastSubmissionId = 1000;

    public int Next() => Interlocked.Increment(ref _lastSubmissionId);
}
