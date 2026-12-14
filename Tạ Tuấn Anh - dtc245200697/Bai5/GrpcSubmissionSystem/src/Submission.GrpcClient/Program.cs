using System.Text;
using System.Text.Json;
using EduSubmit.Grpc;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;

var gradingUrl = args.Length > 0 ? args[0] : "http://localhost:5101";

using var channel = GrpcChannel.ForAddress(gradingUrl);
var grading = new GradingService.GradingServiceClient(channel);

var answer = "gRPC dung hop dong .proto de tao client stub va server stub.";
var req = new GradeSubmissionRequest
{
    SubmissionId = 1001,
    AssignmentId = 1,
    StudentId = "SV001",
    AnswerText = answer
};

Console.WriteLine($"(1) Ket noi truc tiep Grading.GrpcService tai {gradingUrl}");
var reply = await grading.GradeSubmissionAsync(req, deadline: DateTime.UtcNow.AddSeconds(3));

Console.WriteLine("(2) Ket qua cham bai qua gRPC:");
Console.WriteLine($"    SubmissionId : {reply.SubmissionId}");
Console.WriteLine($"    Score        : {reply.Score}");
Console.WriteLine($"    Feedback     : {reply.Feedback}");
Console.WriteLine($"    Grader       : {reply.Grader}");

var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

var reqJson = JsonSerializer.Serialize(new
{
    submissionId = req.SubmissionId,
    assignmentId = req.AssignmentId,
    studentId = req.StudentId,
    answerText = req.AnswerText
}, jsonOptions);

var replyJson = JsonSerializer.Serialize(new
{
    submissionId = reply.SubmissionId,
    score = reply.Score,
    feedback = reply.Feedback,
    grader = reply.Grader
}, jsonOptions);

var reqJsonBytes = Encoding.UTF8.GetByteCount(reqJson);
var reqPbBytes = req.CalculateSize() + 5; // 5 byte khung gRPC + noi dung Protobuf

var replyJsonBytes = Encoding.UTF8.GetByteCount(replyJson);
var replyPbBytes = reply.CalculateSize() + 5;

var totalJson = reqJsonBytes + replyJsonBytes;
var totalPb = reqPbBytes + replyPbBytes;
var ratio = (double)totalPb / totalJson * 100.0;

Console.WriteLine();
Console.WriteLine("(3) So kich thuoc noi dung goi tin (byte):");
Console.WriteLine($"    Yeu cau  : JSON {reqJsonBytes,3} B | Protobuf {reqPbBytes,3} B ({req.CalculateSize()} B + 5 B khung)");
Console.WriteLine($"    Phan hoi : JSON {replyJsonBytes,3} B | Protobuf {replyPbBytes,3} B ({reply.CalculateSize()} B + 5 B khung)");
Console.WriteLine($"    Tong     : JSON {totalJson,3} B | Protobuf {totalPb,3} B (Protobuf = {ratio:F1}% JSON)");
Console.WriteLine();
Console.WriteLine($"Protobuf request (hex): {Convert.ToHexString(req.ToByteArray())}");

Console.WriteLine();
Console.WriteLine("(4) BT1 - GetSubmissionHistory:");
await grading.GradeSubmissionAsync(new GradeSubmissionRequest
{
    SubmissionId = 1002,
    AssignmentId = 2,
    StudentId = "SV001",
    AnswerText = "gRPC su dung HTTP/2 va Protocol Buffers giup cac dich vu noi bo giao tiep nhanh, gon va an toan kieu luc bien dich."
}, deadline: DateTime.UtcNow.AddSeconds(3));

var history = await grading.GetSubmissionHistoryAsync(
    new HistoryRequest { StudentId = "SV001" },
    deadline: DateTime.UtcNow.AddSeconds(3));

Console.WriteLine($"    Lich su cua {history.StudentId} ({history.Records.Count} ban ghi):");
foreach (var r in history.Records)
{
    Console.WriteLine($"    - bai {r.SubmissionId} (BT {r.AssignmentId}): {r.Score} diem luc {r.GradedAt}");
}

try
{
    await grading.GetSubmissionHistoryAsync(
        new HistoryRequest { StudentId = "" },
        deadline: DateTime.UtcNow.AddSeconds(3));
}
catch (RpcException ex)
{
    Console.WriteLine($"    student_id rong -> Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
}
