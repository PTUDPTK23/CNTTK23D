using Grpc.Core;
using System.Text;
using System.Text.Json;
using EduSubmit.Grpc;
using Grpc.Net.Client;

var gradingUrl = args.Length > 0
    ? args[0]
    : "http://localhost:5101";

using var channel = GrpcChannel.ForAddress(gradingUrl);
var client = new GradingService.GradingServiceClient(channel);

var answer =
    "gRPC dung hop dong .proto de tao client stub va server stub.";

var request = new GradeSubmissionRequest
{
    SubmissionId = 1001,
    AssignmentId = 1,
    StudentId = "SV001",
    AnswerText = answer
};

var reply = await client.GradeSubmissionAsync(request);

Console.WriteLine(
    $"Goi gRPC truc tiep: bai {reply.SubmissionId}, " +
    $"{reply.Score} diem, grader = {reply.Grader}");

var jsonRequest = JsonSerializer.Serialize(new
{
    submissionId = request.SubmissionId,
    assignmentId = request.AssignmentId,
    studentId = request.StudentId,
    answerText = request.AnswerText
});

var jsonReply = JsonSerializer.Serialize(new
{
    submissionId = reply.SubmissionId,
    score = reply.Score,
    feedback = reply.Feedback,
    grader = reply.Grader
});

var requestJsonBytes = Encoding.UTF8.GetByteCount(jsonRequest);
var replyJsonBytes = Encoding.UTF8.GetByteCount(jsonReply);

var requestProtoBytes = request.CalculateSize() + 5;
var replyProtoBytes = reply.CalculateSize() + 5;

Console.WriteLine(
    $"Yeu cau: JSON {requestJsonBytes} B | Protobuf + khung gRPC {requestProtoBytes} B");

Console.WriteLine(
    $"Phan hoi: JSON {replyJsonBytes} B | Protobuf + khung gRPC {replyProtoBytes} B");

Console.WriteLine(
    $"Tong: JSON {requestJsonBytes + replyJsonBytes} B | " +
    $"Protobuf + khung gRPC {requestProtoBytes + replyProtoBytes} B");
    var history = await client.GetSubmissionHistoryAsync(
    new HistoryRequest { StudentId = "SV001" });

Console.WriteLine($"Lich su cua {history.StudentId}:");

foreach (var row in history.Records)
{
    Console.WriteLine(
        $"Bai {row.SubmissionId}, {row.Score} diem, " +
        $"cham luc {row.GradedAt}");
}

try
{
    await client.GetSubmissionHistoryAsync(
        new HistoryRequest { StudentId = "" });
}
catch (RpcException ex) when (
    ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine(
        $"student_id rong -> {ex.StatusCode}: {ex.Status.Detail}");
}