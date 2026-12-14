using System.Threading.Channels;
using EduSubmit.Grpc;
using Grpc.Core;

namespace Grading.GrpcService.Services;

public sealed class GradingService : EduSubmit.Grpc.GradingService.GradingServiceBase
{
    private readonly GradeHistoryStore _history;
    private readonly ILogger<GradingService> _logger;

    public GradingService(GradeHistoryStore history, ILogger<GradingService> logger)
    {
        _history = history;
        _logger = logger;
    }

    public override Task<GradeSubmissionReply> GradeSubmission(
        GradeSubmissionRequest request,
        ServerCallContext context)
    {
        Validate(request);
        var (score, feedback) = Grade(request.AnswerText);
        var gradedAt = DateTimeOffset.UtcNow.ToString("O");
        _history.Add(new GradeRecord
        {
            SubmissionId = request.SubmissionId,
            AssignmentId = request.AssignmentId,
            StudentId = request.StudentId,
            Score = score,
            Feedback = feedback,
            GradedAt = gradedAt
        });
        _logger.LogInformation("[Grading] chấm bài {SubmissionId} của {StudentId}: {Score} điểm",
            request.SubmissionId, request.StudentId, score);
        return Task.FromResult(Reply(request, score, feedback));
    }

    // Benchmark RPC deliberately avoids logs and persistent history writes.
    public override Task<GradeSubmissionReply> BenchmarkSubmission(
        GradeSubmissionRequest request,
        ServerCallContext context)
    {
        Validate(request);
        var (score, feedback) = Grade(request.AnswerText);
        return Task.FromResult(Reply(request, score, feedback));
    }

    public override Task<HistoryReply> GetSubmissionHistory(
        HistoryRequest request,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.StudentId))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Thiếu student_id."));
        }
        var reply = new HistoryReply();
        reply.Records.Add(_history.ForStudent(request.StudentId));
        return Task.FromResult(reply);
    }

    public override async Task WatchSubmissions(
        WatchRequest request,
        IServerStreamWriter<GradeRecord> responseStream,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.StudentId))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Thiếu student_id."));
        }

        var (id, reader) = _history.Subscribe(request.StudentId);
        try
        {
            await foreach (var record in reader.ReadAllAsync(context.CancellationToken))
            {
                await responseStream.WriteAsync(record);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("WatchSubmissions canceled for {StudentId}", request.StudentId);
        }
        finally
        {
            _history.Unsubscribe(id);
        }
    }

    private static void Validate(GradeSubmissionRequest request)
    {
        if (request.SubmissionId <= 0 || request.AssignmentId <= 0 ||
            string.IsNullOrWhiteSpace(request.StudentId))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                "submission_id, assignment_id và student_id phải hợp lệ."));
        }
    }

    private static (int Score, string Feedback) Grade(string answer)
    {
        var length = answer.Trim().Length;
        var score = length switch { >= 80 => 10, >= 40 => 8, >= 12 => 6, _ => 3 };
        var feedback = score >= 8
            ? "Bài nộp có câu trả lời rõ ràng, đủ thông tin chính."
            : "Bài nộp cần bổ sung lập luận và ví dụ cụ thể hơn.";
        return (score, feedback);
    }

    private static GradeSubmissionReply Reply(GradeSubmissionRequest request, int score, string feedback) =>
        new()
        {
            SubmissionId = request.SubmissionId,
            Score = score,
            Feedback = feedback,
            Grader = "Grading.GrpcService"
        };
}
