using EduSubmit.Grpc;
using EduSubmit.Grading;
using Grpc.Core;

namespace Grading.GrpcService.Services;

public sealed class GradingService : EduSubmit.Grpc.GradingService.GradingServiceBase
{
    private readonly SubmissionHistoryStore _history;

    public GradingService(SubmissionHistoryStore history)
    {
        _history = history;
    }

    public override Task<GradeSubmissionReply> GradeSubmission(
        GradeSubmissionRequest request,
        ServerCallContext context)
    {
        if (request.SubmissionId <= 0 || request.AssignmentId <= 0 ||
            string.IsNullOrWhiteSpace(request.StudentId))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Thong tin bai nop khong hop le."));
        }

        var score = GradingRules.Score(request.AnswerText);
        var feedback = GradingRules.Feedback(score);
        _history.Add(request.SubmissionId, request.AssignmentId, request.StudentId, score, feedback);
        Console.WriteLine($"[Grading] cham bai {request.SubmissionId} cua {request.StudentId}: {score} diem");

        return Task.FromResult(new GradeSubmissionReply
        {
            SubmissionId = request.SubmissionId,
            Score = score,
            Feedback = feedback,
            Grader = "Grading.GrpcService"
        });
    }

    public override Task<HistoryReply> GetSubmissionHistory(
        HistoryRequest request,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.StudentId))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Thieu student_id."));
        }

        var reply = new HistoryReply { StudentId = request.StudentId };
        reply.Records.AddRange(_history.History(request.StudentId));
        return Task.FromResult(reply);
    }
}
