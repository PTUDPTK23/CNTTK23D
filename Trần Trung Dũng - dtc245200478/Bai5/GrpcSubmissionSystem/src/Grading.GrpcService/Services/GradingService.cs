using EduSubmit.Grpc;
using EduSubmit.Grading;
using Grpc.Core;

namespace Grading.GrpcService.Services;

public sealed class GradingService : EduSubmit.Grpc.GradingService.GradingServiceBase
{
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
        Console.WriteLine($"[Grading] cham bai {request.SubmissionId} cua {request.StudentId}: {score} diem");

        return Task.FromResult(new GradeSubmissionReply
        {
            SubmissionId = request.SubmissionId,
            Score = score,
            Feedback = GradingRules.Feedback(score),
            Grader = "Grading.GrpcService"
        });
    }
}
