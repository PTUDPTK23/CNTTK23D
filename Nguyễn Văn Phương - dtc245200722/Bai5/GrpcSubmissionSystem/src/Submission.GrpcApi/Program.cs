using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

var builder = WebApplication.CreateBuilder(args);

// Dia chi dich vu cham doc tu cau hinh, khong ghi cung trong code
var gradingUrl = builder.Configuration["GradingUrl"] ?? "http://localhost:5101";

// Mot kenh dung chung cho ca ung dung (kenh giu ket noi HTTP/2)
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(gradingUrl));
// Client gRPC SINH tu .proto (GrpcServices="Client"), endpoint nao can thi ASP.NET tiem vao
builder.Services.AddSingleton(provider =>
    new GradingService.GradingServiceClient(provider.GetRequiredService<GrpcChannel>()));

var app = builder.Build();

app.MapGet("/", () => $"Submission.GrpcApi dang chay. POST /api/submissions -> gRPC {gradingUrl}");

// Ma bai nop tang dan 1001, 1002... (chua luu that, chi de lich su BT1 phan biet duoc)
var nextSubmissionId = 1000;

// REST (JSON) o bien ngoai -> gRPC (Protobuf) vao dich vu cham ben trong
app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request,
    GradingService.GradingServiceClient gradingClient,
    HttpContext httpContext) =>
{
    var submission = new StoredSubmission(
        Interlocked.Increment(ref nextSubmissionId),
        request.AssignmentId, request.StudentId, request.AnswerText);

    try
    {
        // (2) JSON -> message Protobuf, (3) goi gRPC voi deadline 3 giay
        var reply = await gradingClient.GradeSubmissionAsync(
            new GradeSubmissionRequest
            {
                SubmissionId = submission.SubmissionId,
                AssignmentId = submission.AssignmentId,
                StudentId = submission.StudentId,
                AnswerText = submission.AnswerText
            },
            deadline: DateTime.UtcNow.AddSeconds(3),
            // Nguoi dung dong ket noi -> huy luon loi goi noi bo
            cancellationToken: httpContext.RequestAborted);

        // (4) Ket qua Protobuf -> JSON
        return Results.Ok(new SubmissionResult(
            submission.SubmissionId, reply.Score, reply.Feedback, reply.Grader));
    }
    catch (RpcException ex)
    {
        // Dich vu noi bo hong / qua han -> bao 503 ro rang, khong de 500
        return Results.Problem(
            title: "Dich vu cham bai khong phan hoi",
            detail: $"gRPC {ex.StatusCode}: {ex.Status.Detail}",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();

// DTO REST rieng cua API (khong dung lai message Protobuf ra ngoai)
record SubmitAssignmentRequest(int AssignmentId, string StudentId, string AnswerText);
record StoredSubmission(int SubmissionId, int AssignmentId, string StudentId, string AnswerText);
record SubmissionResult(int SubmissionId, int Score, string Feedback, string Grader);
