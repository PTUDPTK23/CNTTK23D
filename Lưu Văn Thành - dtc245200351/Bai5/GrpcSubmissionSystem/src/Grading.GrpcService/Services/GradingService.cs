using System.Collections.Concurrent;
using EduSubmit.Grpc;
using Grpc.Core;

namespace Grading.GrpcService.Services;

public class GradingService : EduSubmit.Grpc.GradingService.GradingServiceBase
{
    private readonly ILogger<GradingService> _logger;

    // Danh sach luu lich su cac bai da cham (dung ConcurrentBag de an toan khi nhieu yeu cau chay cung luc)
    private static readonly ConcurrentBag<SubmissionHistoryItem> History = new();

    public GradingService(ILogger<GradingService> logger)
    {
        _logger = logger;
    }

    public override Task<GradeSubmissionReply> GradeSubmission(
        GradeSubmissionRequest request,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.StudentId))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "StudentId khong duoc de trong."));
        }

        var length = request.AnswerText?.Trim().Length ?? 0;
        var (score, feedback) = length switch
        {
            >= 80 => (10, "Bai nop rat chi tiet, lap luan day du va ro rang."),
            >= 40 => (8, "Bai nop co cau tra loi ro rang, du thong tin chinh."),
            >= 12 => (6, "Bai nop dat yeu cau co ban, can bo sung them chi tiet."),
            _ => (3, "Noi dung qua ngan, chua du y de dat diem cao.")
        };

        const string grader = "Grading.GrpcService";

        // Moi lan cham xong thi them 1 dong vao lich su
        History.Add(new SubmissionHistoryItem
        {
            SubmissionId = request.SubmissionId,
            AssignmentId = request.AssignmentId,
            StudentId = request.StudentId,
            Score = score,
            Feedback = feedback,
            Grader = grader
        });

        _logger.LogInformation(
            "[Grading] cham bai {SubmissionId} cua {StudentId}: {Score} diem",
            request.SubmissionId,
            request.StudentId,
            score);

        return Task.FromResult(new GradeSubmissionReply
        {
            SubmissionId = request.SubmissionId,
            Score = score,
            Feedback = feedback,
            Grader = grader
        });
    }

    // Ham tra ve danh sach lich su cua 1 sinh vien theo student_id
    public override Task<GetSubmissionHistoryReply> GetSubmissionHistory(
        GetSubmissionHistoryRequest request,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.StudentId))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "StudentId khong duoc de trong."));
        }

        var items = History
            .Where(x => string.Equals(x.StudentId, request.StudentId, StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.SubmissionId)
            .ToList();

        var reply = new GetSubmissionHistoryReply
        {
            StudentId = request.StudentId
        };
        reply.Items.AddRange(items);

        return Task.FromResult(reply);
    }
}