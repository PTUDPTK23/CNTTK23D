using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

var gradingUrl = args.Length > 0 ? args[0] : "http://localhost:5101";
var apiUrl = args.Length > 1 ? args[1] : "http://localhost:5000";
const string answer = "gRPC dung hop dong .proto de tao client stub va server stub.";
using var channel = GrpcChannel.ForAddress(gradingUrl);
var gradingClient = new GradingService.GradingServiceClient(channel);
var request = new GradeSubmissionRequest
{
    SubmissionId = 1001,
    AssignmentId = 1,
    StudentId = "SV001",
    AnswerText = answer
};

var reply = await gradingClient.GradeSubmissionAsync(
    request,
    deadline: DateTime.UtcNow.AddSeconds(3));
Console.WriteLine(
    $"gRPC direct: submission {reply.SubmissionId}, score {reply.Score}, grader {reply.Grader}");

var history = await gradingClient.GetSubmissionHistoryAsync(
    new HistoryRequest { StudentId = request.StudentId },
    deadline: DateTime.UtcNow.AddSeconds(3));
Console.WriteLine($"History for {history.StudentId}: {history.Records.Count} record(s).");
foreach (var record in history.Records)
{
    Console.WriteLine(
        $"  {record.SubmissionId}: assignment {record.AssignmentId}, {record.Score} points, {record.GradedAt}");
}

try
{
    await gradingClient.GetSubmissionHistoryAsync(
        new HistoryRequest { StudentId = "" },
        deadline: DateTime.UtcNow.AddSeconds(3));
}
catch (RpcException exception) when (exception.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Empty student_id: {exception.StatusCode}");
}

var jsonRequestBytes = JsonSerializer.SerializeToUtf8Bytes(new
{
    submissionId = request.SubmissionId,
    assignmentId = request.AssignmentId,
    studentId = request.StudentId,
    answerText = request.AnswerText
}).Length;
var protobufRequestBytes = request.CalculateSize() + 5;
var jsonReplyBytes = JsonSerializer.SerializeToUtf8Bytes(new
{
    submissionId = reply.SubmissionId,
    score = reply.Score,
    feedback = reply.Feedback,
    grader = reply.Grader
}).Length;
var protobufReplyBytes = reply.CalculateSize() + 5;

Console.WriteLine(
    $"One request payload: JSON {jsonRequestBytes} B; Protobuf + 5-byte gRPC frame {protobufRequestBytes} B.");
Console.WriteLine(
    $"One response payload: JSON {jsonReplyBytes} B; Protobuf + 5-byte gRPC frame {protobufReplyBytes} B.");

using var httpClient = new HttpClient { BaseAddress = new Uri(apiUrl) };
var restPayload = new
{
    submissionId = 2001,
    assignmentId = request.AssignmentId,
    studentId = "BENCH",
    answerText = request.AnswerText
};

var timer = Stopwatch.StartNew();
for (var index = 0; index < 100; index++)
{
    using var response = await httpClient.PostAsJsonAsync("/api/grading", restPayload);
    response.EnsureSuccessStatusCode();
}
timer.Stop();
var restElapsed = timer.Elapsed;

timer.Restart();
for (var index = 0; index < 100; index++)
{
    var benchmarkRequest = new GradeSubmissionRequest
    {
        SubmissionId = 2001 + index,
        AssignmentId = request.AssignmentId,
        StudentId = "BENCH",
        AnswerText = request.AnswerText
    };
    _ = await gradingClient.GradeSubmissionAsync(
        benchmarkRequest,
        deadline: DateTime.UtcNow.AddSeconds(3));
}
timer.Stop();

Console.WriteLine($"100 REST calls to {apiUrl}/api/grading: {restElapsed.TotalMilliseconds:F1} ms.");
Console.WriteLine($"100 direct gRPC calls to {gradingUrl}: {timer.Elapsed.TotalMilliseconds:F1} ms.");
