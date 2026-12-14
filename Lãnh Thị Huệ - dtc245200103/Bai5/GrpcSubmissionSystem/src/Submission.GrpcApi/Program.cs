using System.Collections.Concurrent;
using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

var builder = WebApplication.CreateBuilder(args);
var gradingUrl = builder.Configuration["GradingUrl"] ?? "http://localhost:5101";
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(gradingUrl));
builder.Services.AddSingleton(provider =>
    new GradingService.GradingServiceClient(provider.GetRequiredService<GrpcChannel>()));
builder.Services.AddSingleton<SubmissionIdSequence>();

var app = builder.Build();
app.MapGet("/", () => $"Submission.GrpcApi is running. POST /api/submissions -> gRPC {gradingUrl}");

// Benchmark-only REST handler: identical grading result, no gRPC call, history write, or per-request app log.
app.MapPost("/api/grading", (BenchmarkGradeRequest request) =>
{
    if (request.SubmissionId <= 0 || request.AssignmentId <= 0 ||
        string.IsNullOrWhiteSpace(request.StudentId) || string.IsNullOrWhiteSpace(request.AnswerText))
    {
        return Results.BadRequest(new { error = "submissionId, assignmentId, studentId và answerText là bắt buộc." });
    }

    var length = request.AnswerText.Trim().Length;
    var score = length switch { >= 80 => 10, >= 40 => 8, >= 12 => 6, _ => 3 };
    var feedback = score >= 8
        ? "Bài nộp có câu trả lời rõ ràng, đủ thông tin chính."
        : "Bài nộp cần bổ sung lập luận và ví dụ cụ thể hơn.";
    return Results.Ok(new SubmissionResult(request.SubmissionId, score, feedback, "Grading.GrpcService"));
});

app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request,
    GradingService.GradingServiceClient gradingClient,
    SubmissionIdSequence ids) =>
{
    if (request.AssignmentId <= 0 || string.IsNullOrWhiteSpace(request.StudentId) ||
        string.IsNullOrWhiteSpace(request.AnswerText))
    {
        return Results.BadRequest(new { error = "assignmentId, studentId và answerText là bắt buộc." });
    }

    var submissionId = ids.Next();
    try
    {
        var reply = await gradingClient.GradeSubmissionAsync(
            new GradeSubmissionRequest
            {
                SubmissionId = submissionId,
                AssignmentId = request.AssignmentId,
                StudentId = request.StudentId.Trim(),
                AnswerText = request.AnswerText
            },
            deadline: DateTime.UtcNow.AddSeconds(3));

        return Results.Ok(new SubmissionResult(
            reply.SubmissionId, reply.Score, reply.Feedback, reply.Grader));
    }
    catch (RpcException ex)
    {
        return Results.Problem(
            title: "Dịch vụ chấm bài không phản hồi",
            detail: $"gRPC {ex.StatusCode}: {ex.Status.Detail}",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.MapGet("/api/submissions/history/{studentId}", async (
    string studentId,
    GradingService.GradingServiceClient gradingClient) =>
{
    if (string.IsNullOrWhiteSpace(studentId))
    {
        return Results.BadRequest(new { error = "studentId là bắt buộc." });
    }

    try
    {
        var reply = await gradingClient.GetSubmissionHistoryAsync(
            new HistoryRequest { StudentId = studentId },
            deadline: DateTime.UtcNow.AddSeconds(3));
        var records = reply.Records.Select(record => new GradeHistoryItem(
            record.SubmissionId, record.AssignmentId, record.StudentId,
            record.Score, record.Feedback, record.GradedAt));
        return Results.Ok(new GradeHistoryResponse(studentId, records));
    }
    catch (RpcException ex)
    {
        return Results.Problem(
            title: "Dịch vụ chấm bài không phản hồi",
            detail: $"gRPC {ex.StatusCode}: {ex.Status.Detail}",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();

internal sealed record SubmitAssignmentRequest(int AssignmentId, string? StudentId, string? AnswerText);
internal sealed record SubmissionResult(int SubmissionId, int Score, string Feedback, string Grader);
internal sealed record GradeHistoryItem(int SubmissionId, int AssignmentId, string StudentId,
    int Score, string Feedback, string GradedAt);
internal sealed record GradeHistoryResponse(string StudentId, IEnumerable<GradeHistoryItem> Records);

internal sealed class SubmissionIdSequence
{
    private int _lastId = 1000;
    public int Next() => Interlocked.Increment(ref _lastId);
}

internal sealed record BenchmarkGradeRequest(int SubmissionId, int AssignmentId, string? StudentId, string? AnswerText);
