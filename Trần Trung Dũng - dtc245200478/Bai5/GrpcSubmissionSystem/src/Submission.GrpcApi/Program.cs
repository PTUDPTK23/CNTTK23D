using EduSubmit.Grpc;
using EduSubmit.Grading;
using Grpc.Core;
using Grpc.Net.Client;
using Submission.GrpcApi;

var builder = WebApplication.CreateBuilder(args);
var gradingUrl = builder.Configuration["GradingUrl"] ?? "http://localhost:5101";
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(gradingUrl));
builder.Services.AddSingleton(provider =>
    new GradingService.GradingServiceClient(provider.GetRequiredService<GrpcChannel>()));
builder.Services.AddSingleton<SubmissionIdSequence>();

var app = builder.Build();

app.MapGet("/", () => new
{
    service = "Submission.GrpcApi",
    submissionEndpoint = "/api/submissions",
    gradingService = gradingUrl
});

app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request,
    SubmissionIdSequence ids,
    GradingService.GradingServiceClient gradingClient) =>
{
    if (request.AssignmentId <= 0)
    {
        return Results.BadRequest(new { error = "assignmentId phai lon hon 0." });
    }

    if (string.IsNullOrWhiteSpace(request.StudentId))
    {
        return Results.BadRequest(new { error = "studentId khong duoc de trong." });
    }

    if (request.AnswerText is null)
    {
        return Results.BadRequest(new { error = "answerText la truong bat buoc." });
    }

    var submissionId = ids.Next();
    try
    {
        var reply = await gradingClient.GradeSubmissionAsync(
            new GradeSubmissionRequest
            {
                SubmissionId = submissionId,
                AssignmentId = request.AssignmentId,
                StudentId = request.StudentId.Trim(),
                AnswerText = request.AnswerText
            },
            deadline: DateTime.UtcNow.AddSeconds(3));

        return Results.Ok(new SubmissionResult(
            reply.SubmissionId,
            reply.Score,
            reply.Feedback,
            reply.Grader));
    }
    catch (RpcException exception)
    {
        return Results.Problem(
            title: "Dich vu cham bai khong phan hoi",
            detail: $"gRPC {exception.StatusCode}: {exception.Status.Detail}",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.MapPost("/api/grading", (GradeRequest request, SubmissionIdSequence ids) =>
{
    if (request.AssignmentId <= 0)
    {
        return Results.BadRequest(new { error = "assignmentId phai lon hon 0." });
    }

    if (string.IsNullOrWhiteSpace(request.StudentId))
    {
        return Results.BadRequest(new { error = "studentId khong duoc de trong." });
    }

    if (request.AnswerText is null)
    {
        return Results.BadRequest(new { error = "answerText la truong bat buoc." });
    }

    var submissionId = request.SubmissionId is > 0 ? request.SubmissionId.Value : ids.Next();
    var score = GradingRules.Score(request.AnswerText);
    return Results.Ok(new SubmissionResult(
        submissionId,
        score,
        GradingRules.Feedback(score),
        "Grading.GrpcService"));
});

app.Run();
