using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

var builder = WebApplication.CreateBuilder(args);
var gradingUrl = builder.Configuration["GradingUrl"]
    ?? throw new InvalidOperationException("GradingUrl is not configured.");

builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(gradingUrl));
builder.Services.AddSingleton(provider =>
    new GradingService.GradingServiceClient(provider.GetRequiredService<GrpcChannel>()));
builder.Services.AddSingleton<SubmissionIdGenerator>();

var app = builder.Build();

app.MapGet("/", () =>
    "Submission.GrpcApi dang chay. POST /api/submissions -> gRPC http://localhost:5101");

app.MapPost("/api/submissions", async Task<IResult> (
    SubmitAssignmentRequest request,
    GradingService.GradingServiceClient gradingClient,
    SubmissionIdGenerator idGenerator,
    HttpContext httpContext,
    ILogger<Program> logger) =>
{
    if (request.AssignmentId <= 0 ||
        string.IsNullOrWhiteSpace(request.StudentId) ||
        string.IsNullOrWhiteSpace(request.AnswerText))
    {
        return Results.BadRequest(new
        {
            error = "assignmentId, studentId va answerText la bat buoc."
        });
    }

    var submissionId = idGenerator.Next();
    var grpcRequest = new GradeSubmissionRequest
    {
        SubmissionId = submissionId,
        AssignmentId = request.AssignmentId,
        StudentId = request.StudentId,
        AnswerText = request.AnswerText
    };

    try
    {
        var reply = await gradingClient.GradeSubmissionAsync(
            grpcRequest,
            deadline: DateTime.UtcNow.AddSeconds(3),
            cancellationToken: httpContext.RequestAborted);

        return Results.Ok(new SubmissionResult(
            reply.SubmissionId,
            reply.Score,
            reply.Feedback,
            reply.Grader));
    }
    catch (RpcException exception)
    {
        logger.LogError(exception, "Grading gRPC call failed: {StatusCode}", exception.StatusCode);
        return Results.Problem(
            title: "Dich vu cham bai khong phan hoi",
            detail: $"gRPC {exception.StatusCode}: {exception.Status.Detail}",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.MapPost("/api/grading", IResult (
    SubmitAssignmentRequest request,
    SubmissionIdGenerator idGenerator) =>
{
    if (request.AssignmentId <= 0 ||
        string.IsNullOrWhiteSpace(request.StudentId) ||
        string.IsNullOrWhiteSpace(request.AnswerText))
    {
        return Results.BadRequest(new { error = "assignmentId, studentId va answerText la bat buoc." });
    }

    var answerLength = request.AnswerText.Trim().Length;
    var score = answerLength >= 80 ? 10
        : answerLength >= 40 ? 8
        : answerLength >= 12 ? 6
        : 3;
    var feedback = score >= 8
        ? "Bai nop co cau tra loi ro rang, du thong tin chinh."
        : "Bai nop can bo sung lap luan va vi du cu the hon.";

    return Results.Ok(new SubmissionResult(
        idGenerator.Next(),
        score,
        feedback,
        "Submission.GrpcApi"));
});

app.Run();

internal sealed record SubmitAssignmentRequest(
    int AssignmentId,
    string StudentId,
    string AnswerText);

internal sealed record SubmissionResult(
    int SubmissionId,
    int Score,
    string Feedback,
    string Grader);

internal sealed class SubmissionIdGenerator
{
    private int _lastId = 1000;

    public int Next() => Interlocked.Increment(ref _lastId);
}
