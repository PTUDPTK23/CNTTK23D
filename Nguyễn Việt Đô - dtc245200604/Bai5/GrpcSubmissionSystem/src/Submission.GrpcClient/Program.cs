using System.Text;
using System.Text.Json;
using EduSubmit.Grpc;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;

using var channel = GrpcChannel.ForAddress(args.Length > 0 ? args[0] : "http://localhost:5101");
var grading = new GradingService.GradingServiceClient(channel);
var sample = new GradeSubmissionRequest
{
    SubmissionId = 9002,
    AssignmentId = 1,
    StudentId = "SV001",
    AnswerText = "gRPC dung hop dong .proto de tao client stub va server stub."
};

try
{
    var reply = await grading.GradeSubmissionAsync(sample, deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"GradeSubmission: bai {reply.SubmissionId}, {reply.Score} diem, grader = {reply.Grader}");
    Console.WriteLine($"Nhan xet: {reply.Feedback}");

    var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
    var requestJson = JsonSize(new { sample.SubmissionId, sample.AssignmentId, sample.StudentId, sample.AnswerText });
    var replyJson = JsonSize(new { reply.SubmissionId, reply.Score, reply.Feedback, reply.Grader });
    var requestGrpc = sample.CalculateSize() + 5;
    var replyGrpc = reply.CalculateSize() + 5;
    Console.WriteLine($"Yeu cau : JSON {requestJson} B | gRPC/Protobuf {requestGrpc} B");
    Console.WriteLine($"Phan hoi: JSON {replyJson} B | gRPC/Protobuf {replyGrpc} B");
    Console.WriteLine($"Tong    : JSON {requestJson + replyJson} B | gRPC/Protobuf {requestGrpc + replyGrpc} B");
    Console.WriteLine($"Protobuf hex: {Convert.ToHexString(sample.ToByteArray())}");

    var history = await grading.GetSubmissionHistoryAsync(new HistoryRequest { StudentId = sample.StudentId }, deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"GetSubmissionHistory({history.StudentId}): {history.Records.Count} bai");
    foreach (var record in history.Records)
        Console.WriteLine($"  Bai {record.SubmissionId}, bai tap {record.AssignmentId}: {record.Score} diem luc {record.GradedAt}");

    int JsonSize<T>(T value) => Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(value, options));
    return 0;
}
catch (RpcException ex)
{
    Console.WriteLine($"Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
    return 1;
}
