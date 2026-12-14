using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

var builder = WebApplication.CreateBuilder(args);

// Địa chỉ dịch vụ chấm đọc từ cấu hình, không ghi cứng trong code.
var gradingUrl = builder.Configuration["GradingUrl"] ?? "http://localhost:5101";

// Một kênh HTTP/2 dùng chung cho cả ứng dụng; client gRPC đăng ký vào DI.
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(gradingUrl));
builder.Services.AddSingleton(provider =>
    new GradingService.GradingServiceClient(provider.GetRequiredService<GrpcChannel>()));

var app = builder.Build();

app.MapGet("/", () => $"Submission.GrpcApi dang chay. POST /api/submissions -> gRPC {gradingUrl}");

var nextSubmissionId = 1000;

// REST ở biên ngoài: JSON vào -> Protobuf -> gRPC -> JSON ra.
app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request,
    GradingService.GradingServiceClient gradingClient,
    HttpContext http) =>
{
    // Sửa lỗi code mẫu: thiếu answerText thì Protobuf ném ArgumentNullException (500). Kiểm tra ở biên, trả 400.
    if (string.IsNullOrWhiteSpace(request.StudentId) || string.IsNullOrWhiteSpace(request.AnswerText))
        return Results.BadRequest(new { error = "studentId va answerText khong duoc rong." });

    var submission = new StoredSubmission(Interlocked.Increment(ref nextSubmissionId),
        request.AssignmentId, request.StudentId, request.AnswerText);
    try
    {
        var reply = await gradingClient.GradeSubmissionAsync(
            new GradeSubmissionRequest
            {
                SubmissionId = submission.SubmissionId,
                AssignmentId = submission.AssignmentId,
                StudentId = submission.StudentId,
                AnswerText = submission.AnswerText
            },
            deadline: DateTime.UtcNow.AddSeconds(3),
            cancellationToken: http.RequestAborted);

        return Results.Ok(new SubmissionResult(submission.SubmissionId, reply.Score, reply.Feedback, reply.Grader));
    }
    catch (RpcException ex)
    {
        // Dịch vụ nội bộ hỏng hoặc quá hạn: báo 503 rõ ràng, không để 500.
        return Results.Problem(
            title: "Dich vu cham bai khong phan hoi",
            detail: $"gRPC {ex.StatusCode}: {ex.Status.Detail}",
            statusCode: 503);
    }
});

app.Run();

record SubmitAssignmentRequest(int AssignmentId, string? StudentId, string? AnswerText);
record StoredSubmission(int SubmissionId, int AssignmentId, string StudentId, string AnswerText);
record SubmissionResult(int SubmissionId, int Score, string Feedback, string Grader);
