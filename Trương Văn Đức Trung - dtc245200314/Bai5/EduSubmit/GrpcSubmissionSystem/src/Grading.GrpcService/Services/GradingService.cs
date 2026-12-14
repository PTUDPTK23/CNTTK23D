using EduSubmit.Grpc;
using Grpc.Core;

namespace Grading.GrpcService.Services;

public sealed class GradingService(GradingStore store) : EduSubmit.Grpc.GradingService.GradingServiceBase
{
    public override Task<GradeSubmissionReply> GradeSubmission(
        GradeSubmissionRequest request, ServerCallContext context)
    {
        if (request.AssignmentId <= 0)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "assignmentId phai lon hon 0."));
        if (string.IsNullOrWhiteSpace(request.StudentId))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "studentId khong duoc de trong."));

        var answer = request.AnswerText.Trim();
        var score = answer.Length switch { >= 80 => 10, >= 40 => 8, >= 12 => 6, _ => 3 };
        var feedback = score >= 8
            ? "Bai nop co cau tra loi ro rang, du thong tin chinh."
            : "Bai nop can bo sung lap luan va vi du cu the hon.";
        var saved = store.Add(request, score, feedback);
        Console.WriteLine($"[Grading] cham bai {saved.SubmissionId} cua {saved.StudentId}: {score} diem");
        return Task.FromResult(new GradeSubmissionReply
        {
            SubmissionId = saved.SubmissionId,
            Score = saved.Score,
            Feedback = saved.Feedback,
            Grader = "Grading.GrpcService"
        });
    }

    public override Task<HistoryReply> GetSubmissionHistory(HistoryRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.StudentId))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "studentId khong duoc de trong."));
        var reply = new HistoryReply { StudentId = request.StudentId };
        reply.Records.AddRange(store.GetHistory(request.StudentId));
        return Task.FromResult(reply);
    }
}
