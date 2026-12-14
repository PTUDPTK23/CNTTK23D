using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;
using Submission.GrpcApi.Models;

var builder = WebApplication.CreateBuilder(args);
var gradingUrl = builder.Configuration["GradingUrl"] ?? "http://localhost:5101";
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(gradingUrl));
builder.Services.AddSingleton(provider =>
    new GradingService.GradingServiceClient(provider.GetRequiredService<GrpcChannel>()));
builder.Services.AddSingleton<SubmissionSequence>();

var app = builder.Build();
app.MapGet("/", () => $"Submission.GrpcApi dang chay. POST /api/submissions -> gRPC {gradingUrl}");
app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest? request,
    GradingService.GradingServiceClient gradingClient,
    SubmissionSequence sequence,
    CancellationToken cancellationToken) =>
{
    if (request is null)
        return Results.BadRequest(new { error = "Body JSON khong hop le." });
    if (request.AssignmentId <= 0)
        return Results.BadRequest(new { error = "assignmentId phai lon hon 0." });
    if (string.IsNullOrWhiteSpace(request.StudentId))
        return Results.BadRequest(new { error = "studentId khong duoc de trong." });

    var answer = request.AnswerText ?? string.Empty;
    var submission = new StoredSubmission(sequence.Next(), request.AssignmentId, request.StudentId.Trim(), answer);
    try
    {
        var reply = await gradingClient.GradeSubmissionAsync(new GradeSubmissionRequest
        {
            SubmissionId = submission.SubmissionId,
            AssignmentId = submission.AssignmentId,
            StudentId = submission.StudentId,
            AnswerText = submission.AnswerText
        }, deadline: DateTime.UtcNow.AddSeconds(3), cancellationToken: cancellationToken);

        return Results.Ok(new SubmissionResult(reply.SubmissionId, reply.Score, reply.Feedback, reply.Grader));
    }
    catch (RpcException ex)
    {
        return Results.Problem(
            title: "Dich vu cham bai khong phan hoi",
            detail: $"gRPC {ex.StatusCode}: {ex.Status.Detail}",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();

sealed class SubmissionSequence
{
    private int _current = 1000;
    public int Next() => Interlocked.Increment(ref _current);
}
