using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

var builder = WebApplication.CreateBuilder(args);
var gradingUrl = builder.Configuration["GradingUrl"] ?? "http://localhost:5101";
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(gradingUrl));
builder.Services.AddSingleton(provider =>
    new GradingService.GradingServiceClient(provider.GetRequiredService<GrpcChannel>()));

var app = builder.Build();
app.MapGet("/", () => $"Submission.GrpcApi dang chay. POST /api/submissions -> gRPC {gradingUrl}");
app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request,
    GradingService.GradingServiceClient gradingClient,
    CancellationToken requestAborted) =>
{
    if (request.AssignmentId <= 0 || string.IsNullOrWhiteSpace(request.StudentId) ||
        string.IsNullOrWhiteSpace(request.AnswerText))
    {
        return Results.Problem(title: "Du lieu luot nop khong hop le",
            detail: "Can assignmentId duong, studentId va answerText.", statusCode: 400);
    }

    // Theo ví dụ trang 56, ID cố định và dữ liệu chưa được lưu.
    var submission = new GradeSubmissionRequest
    {
        SubmissionId = 1001,
        AssignmentId = request.AssignmentId,
        StudentId = request.StudentId,
        AnswerText = request.AnswerText
    };

    try
    {
        var reply = await gradingClient.GradeSubmissionAsync(submission,
            deadline: DateTime.UtcNow.AddSeconds(3),
            cancellationToken: requestAborted);
        return Results.Ok(new SubmissionResult(reply.SubmissionId, reply.Score, reply.Feedback, reply.Grader));
    }
    catch (RpcException ex) when (!requestAborted.IsCancellationRequested)
    {
        return Results.Problem(title: "Dich vu cham bai khong phan hoi",
            detail: $"gRPC {ex.StatusCode}: {ex.Status.Detail}", statusCode: 503);
    }
});

app.Run();

record SubmitAssignmentRequest(int AssignmentId = 0, string? StudentId = null, string? AnswerText = null);
record SubmissionResult(int SubmissionId, int Score, string Feedback, string Grader);
