using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

var builder = WebApplication.CreateBuilder(args);
var gradingAddress = builder.Configuration["GradingUrl"] ?? "http://localhost:5101";
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(gradingAddress));
builder.Services.AddSingleton(services =>
    new GradingService.GradingServiceClient(services.GetRequiredService<GrpcChannel>()));

var app = builder.Build();
var sequence = 1000;

app.MapGet("/", () => Results.Ok(new { service = "Submission.GrpcApi", gradingUrl = gradingAddress }));
app.MapPost("/api/submissions", async (SubmissionInput input, GradingService.GradingServiceClient grading,
    CancellationToken cancellationToken) =>
{
    if (input.AssignmentId <= 0 || string.IsNullOrWhiteSpace(input.StudentId) || string.IsNullOrWhiteSpace(input.AnswerText))
        return Results.BadRequest(new { error = "Can assignmentId duong, studentId va answerText." });

    var request = new GradeSubmissionRequest
    {
        SubmissionId = Interlocked.Increment(ref sequence),
        AssignmentId = input.AssignmentId,
        StudentId = input.StudentId.Trim(),
        AnswerText = input.AnswerText.Trim()
    };

    try
    {
        using var call = grading.GradeSubmissionAsync(request, deadline: DateTime.UtcNow.AddSeconds(3),
            cancellationToken: cancellationToken);
        var reply = await call.ResponseAsync;
        return Results.Ok(new { reply.SubmissionId, reply.Score, reply.Feedback, reply.Grader });
    }
    catch (RpcException error) when (error.StatusCode == StatusCode.InvalidArgument)
    {
        return Results.BadRequest(new { error = error.Status.Detail });
    }
    catch (RpcException error)
    {
        cancellationToken.ThrowIfCancellationRequested();
        app.Logger.LogWarning(error, "Loi goi Grading cho luot nop {SubmissionId}.", request.SubmissionId);
        return Results.Problem(title: "Dich vu cham bai tam thoi khong san sang.",
            detail: $"gRPC {error.StatusCode}", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();

sealed record SubmissionInput(int AssignmentId, string? StudentId, string? AnswerText);
