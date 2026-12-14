using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);
var builder = WebApplication.CreateBuilder(args);
var gradingUrl = builder.Configuration["GradingUrl"] ?? "http://localhost:5101";
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(gradingUrl));
builder.Services.AddSingleton(provider => new GradingService.GradingServiceClient(
    provider.GetRequiredService<GrpcChannel>()));

var app = builder.Build();
app.MapGet("/", () => $"Submission.GrpcApi dang chay. POST /api/submissions -> gRPC {gradingUrl}");

app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest? request,
    GradingService.GradingServiceClient gradingClient,
    HttpContext http) =>
{
    if (request is null)
        return Results.BadRequest(new { error = "Body JSON khong hop le." });
    if (request.AssignmentId <= 0 || string.IsNullOrWhiteSpace(request.StudentId) ||
        string.IsNullOrWhiteSpace(request.AnswerText))
        return Results.BadRequest(new { error = "assignmentId, studentId va answerText la bat buoc." });

    try
    {
        var reply = await gradingClient.GradeSubmissionAsync(new GradeSubmissionRequest
        {
            SubmissionId = 0,
            AssignmentId = request.AssignmentId,
            StudentId = request.StudentId.Trim(),
            AnswerText = request.AnswerText.Trim()
        }, deadline: DateTime.UtcNow.AddSeconds(3), cancellationToken: http.RequestAborted);
        return Results.Ok(new SubmissionResult(reply.SubmissionId, reply.Score, reply.Feedback, reply.Grader));
    }
    catch (RpcException ex)
    {
        var status = ex.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded ? 503 : 502;
        return Results.Problem(title: "Dich vu cham bai khong phan hoi",
            detail: $"gRPC {ex.StatusCode}: {ex.Status.Detail}", statusCode: status);
    }
});

app.MapGet("/api/submissions/{studentId}/history", async (
    string studentId, GradingService.GradingServiceClient gradingClient, HttpContext http) =>
{
    try
    {
        var result = await gradingClient.GetSubmissionHistoryAsync(new HistoryRequest { StudentId = studentId },
            deadline: DateTime.UtcNow.AddSeconds(3), cancellationToken: http.RequestAborted);
        return Results.Ok(result);
    }
    catch (RpcException ex)
    {
        return Results.Problem(title: "Khong lay duoc lich su cham bai",
            detail: $"gRPC {ex.StatusCode}: {ex.Status.Detail}", statusCode: 503);
    }
});
app.Run();

public sealed record SubmitAssignmentRequest(int AssignmentId, string? StudentId, string? AnswerText);
public sealed record SubmissionResult(int SubmissionId, int Score, string Feedback, string Grader);
