using EduSubmit.Grpc;
using Grpc.Core;

namespace Grading.GrpcService.Services;

public sealed class GradingService(GradingHistoryStore history) : EduSubmit.Grpc.GradingService.GradingServiceBase
{
    public override Task<GradeSubmissionReply> GradeSubmission(
        GradeSubmissionRequest request, ServerCallContext context)
    {
        context.CancellationToken.ThrowIfCancellationRequested();
        var answer = request.AnswerText.Trim();
        var length = answer.Length;
        var score = length >= 80 ? 10 : length >= 40 ? 8 : length >= 12 ? 6 : 3;
        var feedback = length >= 80
            ? "Bai nop dat do dai tot."
            : length >= 40
                ? "Bai nop co cau tra loi ro rang, du y."
                : length >= 12
                    ? "Bai nop co y chinh nhung can mo rong."
                    : "Bai nop qua ngan, can bo sung noi dung.";
        var record = history.Add(new GradeRecord
        {
            SubmissionId = request.SubmissionId,
            AssignmentId = request.AssignmentId,
            StudentId = request.StudentId,
            Score = score,
            Feedback = feedback,
            GradedAt = DateTimeOffset.UtcNow.ToString("O")
        });
        Console.WriteLine($"[Grading] cham bai {request.SubmissionId} cua {request.StudentId}: {score} diem");
        return Task.FromResult(new GradeSubmissionReply
        {
            SubmissionId = record.SubmissionId,
            Score = record.Score,
            Feedback = record.Feedback,
            Grader = "Grading.GrpcService"
        });
    }

    public override Task<HistoryReply> GetSubmissionHistory(HistoryRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.StudentId))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Thieu student_id."));
        var reply = new HistoryReply { StudentId = request.StudentId };
        reply.Records.AddRange(history.Get(request.StudentId));
        return Task.FromResult(reply);
    }

    public override async Task WatchSubmissions(WatchRequest request,
        IServerStreamWriter<GradeRecord> responseStream, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.StudentId))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Thieu student_id."));
        var (id, reader) = history.Subscribe(request.StudentId);
        try
        {
            await foreach (var record in reader.ReadAllAsync(context.CancellationToken))
                await responseStream.WriteAsync(record);
        }
        catch (OperationCanceledException) { }
        finally { history.Unsubscribe(request.StudentId, id); }
    }
}
