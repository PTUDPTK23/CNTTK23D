using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);
var builder = WebApplication.CreateBuilder(args);
var gradingUrl = builder.Configuration["GradingUrl"] ?? "http://localhost:5101";
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(gradingUrl));
builder.Services.AddSingleton(provider => new EduSubmit.Grpc.GradingService.GradingServiceClient(
    provider.GetRequiredService<GrpcChannel>()));
var app = builder.Build();
var nextSubmissionId = 1000;

app.MapGet("/", () => $"Submission.GrpcApi dang chay. POST /api/submissions -> gRPC {gradingUrl}");
app.MapPost("/api/submissions", async (SubmitAssignmentRequest request,
    EduSubmit.Grpc.GradingService.GradingServiceClient gradingClient, HttpContext context) =>
{
    if (request.AssignmentId <= 0)
        return Results.BadRequest(new { error = "assignmentId phai lon hon 0." });
    if (string.IsNullOrWhiteSpace(request.StudentId))
        return Results.BadRequest(new { error = "studentId khong duoc de trong." });
    if (request.AnswerText is null)
        return Results.BadRequest(new { error = "answerText khong duoc thieu." });

    var submissionId = Interlocked.Increment(ref nextSubmissionId);
    try
    {
        var reply = await gradingClient.GradeSubmissionAsync(new GradeSubmissionRequest
        {
            SubmissionId = submissionId,
            AssignmentId = request.AssignmentId,
            StudentId = request.StudentId,
            AnswerText = request.AnswerText
        }, deadline: DateTime.UtcNow.AddSeconds(3), cancellationToken: context.RequestAborted);
        return Results.Ok(new SubmissionResult(reply.SubmissionId, reply.Score, reply.Feedback, reply.Grader));
    }
    catch (RpcException ex)
    {
        return Results.Problem(title: "Dich vu cham bai khong phan hoi",
            detail: $"gRPC {ex.StatusCode}: {ex.Status.Detail}", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});
app.Run();

record SubmitAssignmentRequest(int AssignmentId, string StudentId, string? AnswerText);
record SubmissionResult(int SubmissionId, int Score, string Feedback, string Grader);
