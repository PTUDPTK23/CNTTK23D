using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

var builder = WebApplication.CreateBuilder(args);
var gradingUrl = builder.Configuration["GradingUrl"] ?? "http://localhost:5101";
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(gradingUrl));
builder.Services.AddSingleton(services =>
    new GradingService.GradingServiceClient(services.GetRequiredService<GrpcChannel>()));

var app = builder.Build();
var lastSubmissionId = 1000;
app.MapGet("/", () => Results.Ok(new { service = "Submission.GrpcApi", gradingUrl }));

app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest input, GradingService.GradingServiceClient grading, CancellationToken cancellation) =>
{
    if (input.AssignmentId <= 0 || string.IsNullOrWhiteSpace(input.StudentId) ||
        string.IsNullOrWhiteSpace(input.AnswerText))
        return Results.Problem(title: "Can assignmentId, studentId va answerText.", statusCode: 400);

    var request = new GradeSubmissionRequest
    {
        SubmissionId = Interlocked.Increment(ref lastSubmissionId),
        AssignmentId = input.AssignmentId,
        StudentId = input.StudentId.Trim(),
        AnswerText = input.AnswerText.Trim()
    };

    try
    {
        using var call = grading.GradeSubmissionAsync(request,
            deadline: DateTime.UtcNow.AddSeconds(3), cancellationToken: cancellation);
        var reply = await call.ResponseAsync;
        return Results.Ok(new { reply.SubmissionId, reply.Score, reply.Feedback, reply.Grader });
    }
    catch (RpcException error) when (error.StatusCode == StatusCode.InvalidArgument)
    {
        return Results.Problem(title: "Du lieu nop bai khong hop le.", detail: error.Status.Detail, statusCode: 400);
    }
    catch (RpcException error)
    {
        return Results.Problem(title: "Dich vu cham bai khong phan hoi.",
            detail: $"gRPC {error.StatusCode}: {error.Status.Detail}", statusCode: 503);
    }
});

app.Run();

sealed record SubmitAssignmentRequest(int AssignmentId, string? StudentId, string? AnswerText);
