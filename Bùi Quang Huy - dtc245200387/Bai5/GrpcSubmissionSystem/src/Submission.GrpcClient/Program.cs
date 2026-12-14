using System.Text;
using System.Text.Json;
using EduSubmit.Grpc;
using Google.Protobuf;
using Grpc.Net.Client;

const int grpcFrameBytes = 5;
var gradingUrl = args.ElementAtOrDefault(0) ?? "http://localhost:5101";

using var channel = GrpcChannel.ForAddress(gradingUrl);
var grading = new GradingService.GradingServiceClient(channel);

if (args.ElementAtOrDefault(1) is { } studentId)
{
    var history = await grading.GetSubmissionHistoryAsync(
        new HistoryRequest { StudentId = studentId },
        deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"Lich su nop bai cua {history.StudentId}: {history.Records.Count} bai");
    foreach (var record in history.Records)
    {
        Console.WriteLine($"Bai {record.SubmissionId} (de {record.AssignmentId}): {record.Score} diem luc {record.GradedAt}");
    }
    return;
}

var request = new GradeSubmissionRequest
{
    SubmissionId = 1001,
    AssignmentId = 1,
    StudentId = "SV001",
    AnswerText = "gRPC dung hop dong .proto de tao client stub va server stub."
};

var reply = await grading.GradeSubmissionAsync(request, deadline: DateTime.UtcNow.AddSeconds(3));
Console.WriteLine($"Bai nop {reply.SubmissionId}: {reply.Score} diem ({reply.Grader})");

var requestJson = Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(new
{
    submissionId = request.SubmissionId,
    assignmentId = request.AssignmentId,
    studentId = request.StudentId,
    answerText = request.AnswerText
}));
var replyJson = Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(new
{
    submissionId = reply.SubmissionId,
    score = reply.Score,
    feedback = reply.Feedback,
    grader = reply.Grader
}));

var requestFramedBytes = request.CalculateSize() + grpcFrameBytes;
var replyFramedBytes = reply.CalculateSize() + grpcFrameBytes;
Console.WriteLine("So kich thuoc noi dung (byte)");
Console.WriteLine($"Yeu cau  : JSON {requestJson,4} | Protobuf {requestFramedBytes,3}");
Console.WriteLine($"Phan hoi : JSON {replyJson,4} | Protobuf {replyFramedBytes,3}");
Console.WriteLine($"Tong     : JSON {requestJson + replyJson,4} | Protobuf {requestFramedBytes + replyFramedBytes,3}");
Console.WriteLine("Protobuf gom 5 byte khung gRPC moi thong diep, chua tinh header HTTP/2.");
Console.WriteLine($"Protobuf (hex): {Convert.ToHexString(request.ToByteArray())}");
