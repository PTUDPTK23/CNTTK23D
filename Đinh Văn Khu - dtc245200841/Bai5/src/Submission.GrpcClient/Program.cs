using System.Text.Json;
using System.Text.Json.Serialization;
using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

var gradingUrl = args.ElementAtOrDefault(0) ?? "http://localhost:5101";
var studentId = args.ElementAtOrDefault(1) ?? "SV001";
var answer = args.ElementAtOrDefault(2) ??
    "gRPC dung hop dong proto de tao client stub va server stub; API ben ngoai van nhan JSON.";

using var channel = GrpcChannel.ForAddress(gradingUrl);
var client = new GradingService.GradingServiceClient(channel);
var request = new GradeSubmissionRequest
{
    SubmissionId = 1001,
    AssignmentId = 1,
    StudentId = studentId,
    AnswerText = answer
};

try
{
    var reply = await client.GradeSubmissionAsync(request, deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"GradeSubmission: bai {reply.SubmissionId}, {reply.Score} diem, {reply.Grader}");

    var history = await client.GetSubmissionHistoryAsync(
        new HistoryRequest { StudentId = studentId }, deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"GetSubmissionHistory({studentId}): {history.Records.Count} bai");
    foreach (var record in history.Records)
        Console.WriteLine($"  bai {record.SubmissionId}: {record.Score} diem luc {record.GradedAt.ToDateTime():O}");

    var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
    var jsonRequest = JsonSerializer.SerializeToUtf8Bytes(new
    {
        submissionId = request.SubmissionId,
        assignmentId = request.AssignmentId,
        studentId = request.StudentId,
        answerText = request.AnswerText
    }, jsonOptions);
    var protobufRequestBytes = request.CalculateSize() + 5; // 5-byte gRPC message prefix
    Console.WriteLine($"Yeu cau mau: JSON {jsonRequest.Length} B; Protobuf + prefix {protobufRequestBytes} B");
    Console.WriteLine("So sanh tren la kich thuoc noi dung request; chua tinh HTTP/2 headers va framing cua TCP.");
}
catch (RpcException ex)
{
    Console.Error.WriteLine($"Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
    Environment.ExitCode = 1;
}
