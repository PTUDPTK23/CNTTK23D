using EduSubmit.Grpc;
using Grpc.Core;

sealed class GradingEndpoint(SubmissionHistory history, ILogger<GradingEndpoint> logger)
    : GradingService.GradingServiceBase
{
    public override Task<GradeSubmissionReply> GradeSubmission(GradeSubmissionRequest request, ServerCallContext context)
    {
        var answer = request.AnswerText.Trim();
        var student = request.StudentId.Trim();
        if (request.AssignmentId <= 0 || request.SubmissionId <= 0 || student.Length == 0 || answer.Length == 0)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Thong tin luot nop khong hop le."));

        context.CancellationToken.ThrowIfCancellationRequested();
        var score = answer.Length switch
        {
            >= 80 => 10,
            >= 40 => 8,
            >= 12 => 6,
            _ => 3
        };
        var feedback = score >= 8 ? "Cau tra loi dat yeu cau." : "Can trinh bay day du hon.";
        history.Add(new GradeRecord
        {
            SubmissionId = request.SubmissionId,
            AssignmentId = request.AssignmentId,
            StudentId = student,
            Score = score,
            Feedback = feedback,
            GradedAt = DateTimeOffset.UtcNow.ToString("O")
        });

        logger.LogInformation("[Grading] Luot nop {SubmissionId} cua {StudentId}: {Score} diem.",
            request.SubmissionId, student, score);
        return Task.FromResult(new GradeSubmissionReply
        {
            SubmissionId = request.SubmissionId,
            Score = score,
            Feedback = feedback,
            Grader = "Grading.GrpcService"
        });
    }

    public override Task<HistoryReply> GetSubmissionHistory(HistoryRequest request, ServerCallContext context)
    {
        var student = ValidateStudent(request.StudentId);

        var reply = new HistoryReply { StudentId = student };
        reply.Records.AddRange(history.Read(student));
        return Task.FromResult(reply);
    }

    public override async Task WatchSubmissions(WatchRequest request, IServerStreamWriter<GradeRecord> stream,
        ServerCallContext context)
    {
        var student = ValidateStudent(request.StudentId);
        var updates = history.Subscribe(student);
        try
        {
            logger.LogInformation("[Watch] Bat dau theo doi {StudentId}.", student);
            await foreach (var record in updates.Reader.ReadAllAsync(context.CancellationToken))
                await stream.WriteAsync(record);
        }
        finally
        {
            history.Unsubscribe(student, updates);
        }
    }

    private static string ValidateStudent(string studentId)
    {
        var normalized = studentId.Trim();
        if (normalized.Length == 0)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Can ma sinh vien."));

        return normalized;
    }
}
