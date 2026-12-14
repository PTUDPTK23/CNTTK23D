using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

var builder = WebApplication.CreateBuilder(args);

// Web API nay dong thoi la MAY KHACH gRPC cua Grading.GrpcService.
var gradingUrl = builder.Configuration["GradingUrl"] ?? "http://localhost:5101";

// Mot kenh dung chung cho ca ung dung: kenh giu ket noi HTTP/2.
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(gradingUrl));
builder.Services.AddSingleton(provider =>
    new GradingService.GradingServiceClient(provider.GetRequiredService<GrpcChannel>()));

var app = builder.Build();

app.MapGet("/", () =>
    $"Submission.GrpcApi dang chay. POST /api/submissions -> gRPC {gradingUrl}");

// Ma bai nop tang dan tu 1001.
var lastSubmissionId = 1000;

// JSON vao -> Protobuf -> gRPC -> Protobuf -> JSON ra
app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request,
    GradingService.GradingServiceClient gradingClient,
    CancellationToken requestAborted) =>
{
    // Chuoi Protobuf khong nhan null: chan o bien ngoai, neu khong API tra 500.
    if (string.IsNullOrWhiteSpace(request.StudentId) || request.AnswerText is null)
        return Results.BadRequest(new ApiError(
            "INVALID_SUBMISSION", "Thieu studentId hoac answerText."));

    var submissionId = Interlocked.Increment(ref lastSubmissionId);

    try
    {
        var reply = await gradingClient.GradeSubmissionAsync(
            new GradeSubmissionRequest
            {
                SubmissionId = submissionId,
                AssignmentId = request.AssignmentId,
                StudentId = request.StudentId,
                AnswerText = request.AnswerText
            },
            deadline: DateTime.UtcNow.AddSeconds(3),
            cancellationToken: requestAborted);

        return Results.Ok(new SubmissionResult(
            reply.SubmissionId, reply.Score, reply.Feedback, reply.Grader));
    }
    catch (RpcException ex)
    {
        // Dich vu noi bo hong hoac qua han: bao ro 503, khong de lot thanh 500.
        return Results.Problem(
            title: "Dich vu cham bai khong phan hoi",
            detail: $"gRPC {ex.StatusCode}: {ex.Status.Detail}",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();

record SubmitAssignmentRequest(int AssignmentId, string? StudentId, string? AnswerText);
record SubmissionResult(int SubmissionId, int Score, string Feedback, string Grader);
record ApiError(string Code, string Message);
