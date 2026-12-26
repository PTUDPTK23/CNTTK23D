namespace Bai6.Contracts;

public sealed record SubmitAssignmentRequest(int AssignmentId, string StudentId, string AnswerText, int Priority = 1);
public sealed record GradingJobMessage(int SubmissionId, int AssignmentId, string StudentId, string AnswerText, int Priority = 1);
public sealed record SubmissionAcceptedResponse(int SubmissionId, string StatusUrl, int Priority);
