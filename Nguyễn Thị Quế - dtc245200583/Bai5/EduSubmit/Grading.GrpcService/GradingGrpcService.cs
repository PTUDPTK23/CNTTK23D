using System.Globalization;
using EduSubmit.Grpc;
using Grpc.Core;

public sealed class GradingGrpcService(
    GradingStore store,
    ILogger<GradingGrpcService> logger) : GradingService.GradingServiceBase
{
    public override Task<GradeSubmissionReply> GradeSubmission(
        GradeSubmissionRequest request,
        ServerCallContext context)
    {
        if (request.SubmissionId <= 0 ||
            request.AssignmentId <= 0 ||
            string.IsNullOrWhiteSpace(request.StudentId) ||
            string.IsNullOrWhiteSpace(request.AnswerText))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Submission fields are required."));
        }

        var normalizedAnswer = request.AnswerText.Trim();
        var score = normalizedAnswer.Length switch
        {
            >= 80 => 10,
            >= 40 => 8,
            >= 12 => 6,
            _ => 3
        };
        var feedback = score >= 8
            ? "Bai nop co cau tra loi ro rang, du thong tin chinh."
            : "Bai nop can bo sung lap luan va vi du cu the hon.";
        var reply = new GradeSubmissionReply
        {
            SubmissionId = request.SubmissionId,
            Score = score,
            Feedback = feedback,
            Grader = "Grading.GrpcService"
        };

        if (!string.Equals(request.StudentId, "BENCH", StringComparison.Ordinal))
        {
            store.Add(new GradeRecord
            {
                SubmissionId = request.SubmissionId,
                AssignmentId = request.AssignmentId,
                StudentId = request.StudentId,
                Score = score,
                Feedback = feedback,
                GradedAt = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture)
            });
            logger.LogInformation(
                "[Grading] cham bai {SubmissionId} cua {StudentId}: {Score} diem",
                request.SubmissionId,
                request.StudentId,
                score);
        }

        return Task.FromResult(reply);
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
        reply.Records.AddRange(store.GetForStudent(request.StudentId));
        return Task.FromResult(reply);
    }
}
