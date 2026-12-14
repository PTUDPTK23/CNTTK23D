using EduSubmit.Grpc;
using Grpc.Core;

sealed class GradingHandler(GradeStore store, ILogger<GradingHandler> logger) : GradingService.GradingServiceBase
{
    public override Task<GradeSubmissionReply> GradeSubmission(GradeSubmissionRequest request, ServerCallContext context)
    {
        var student = RequireStudent(request.StudentId);
        var answer = request.AnswerText.Trim();
        if (request.SubmissionId <= 0 || request.AssignmentId <= 0 || answer.Length == 0)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Can ma luot nop, ma bai tap va cau tra loi."));

        context.CancellationToken.ThrowIfCancellationRequested();
        var score = answer.Length switch { >= 80 => 10, >= 40 => 8, >= 12 => 6, _ => 3 };
        var feedback = score >= 8
            ? "Bai nop co cau tra loi ro rang, du thong tin chinh."
            : "Bai nop can bo sung lap luan va vi du cu the hon.";
        store.Add(new GradeRecord
        {
            SubmissionId = request.SubmissionId,
            AssignmentId = request.AssignmentId,
            StudentId = student,
            Score = score,
            Feedback = feedback,
            GradedAt = DateTimeOffset.UtcNow.ToString("O")
        });
        logger.LogInformation("[Grading] cham bai {Id} cua {Student}: {Score} diem", request.SubmissionId, student, score);
        return Task.FromResult(new GradeSubmissionReply
        {
            SubmissionId = request.SubmissionId, Score = score, Feedback = feedback, Grader = "Grading.GrpcService"
        });
    }

    public override Task<HistoryReply> GetSubmissionHistory(HistoryRequest request, ServerCallContext context)
    {
        var student = RequireStudent(request.StudentId);
        var reply = new HistoryReply { StudentId = student };
        reply.Records.AddRange(store.History(student));
        return Task.FromResult(reply);
    }

    public override async Task WatchSubmissions(
        WatchRequest request, IServerStreamWriter<GradeRecord> stream, ServerCallContext context)
    {
        var student = RequireStudent(request.StudentId);
        var (id, reader) = store.Subscribe(student);
        try
        {
            await foreach (var record in reader.ReadAllAsync(context.CancellationToken))
                await stream.WriteAsync(record);
        }
        finally
        {
            store.Unsubscribe(id);
        }
    }

    private static string RequireStudent(string studentId)
    {
        if (string.IsNullOrWhiteSpace(studentId))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Thieu student_id."));
        return studentId.Trim();
    }
}
