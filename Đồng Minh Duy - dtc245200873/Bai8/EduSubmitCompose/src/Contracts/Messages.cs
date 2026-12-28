namespace Contracts;
public record SubmissionMessage(int SubmissionId,string StudentId,string Content);
public record GradedMessage(int SubmissionId,string StudentId,int Score);
