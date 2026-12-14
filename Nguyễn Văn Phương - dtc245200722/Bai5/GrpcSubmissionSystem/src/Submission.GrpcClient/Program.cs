using System.Text;
using System.Text.Json;
using EduSubmit.Grpc;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;

// Goi thang dich vu cham noi bo (khong qua REST)
var gradingUrl = args.Length > 0 ? args[0] : "http://localhost:5101";
using var channel = GrpcChannel.ForAddress(gradingUrl);
var grading = new GradingService.GradingServiceClient(channel);
Console.WriteLine($"Submission.GrpcClient -> gRPC {gradingUrl}");

var answer = "gRPC dung hop dong .proto de tao client stub va server stub.";
var request = new GradeSubmissionRequest
{
    SubmissionId = 2001, // ma rieng cua may khach, khong trung voi ma do API cap (1001, 1002...)
    AssignmentId = 1,
    StudentId = "SV001",
    AnswerText = answer
};

GradeSubmissionReply reply;
try
{
    // (1) Goi unary nhu goi ham, co deadline 3 giay
    reply = await grading.GradeSubmissionAsync(request, deadline: DateTime.UtcNow.AddSeconds(3));
}
catch (RpcException ex)
{
    Console.WriteLine($"Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
    return;
}

Console.WriteLine();
Console.WriteLine("(1) GradeSubmission (unary)");
Console.WriteLine($"bai {reply.SubmissionId}: {reply.Score} diem - {reply.Feedback} ({reply.Grader})");

// (2) Do kich thuoc noi dung goi tin: JSON (nhu REST) so voi Protobuf (+5 byte khung gRPC)
var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
var reqJson = Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(new
{
    submissionId = request.SubmissionId,
    assignmentId = request.AssignmentId,
    studentId = request.StudentId,
    answerText = request.AnswerText
}, jsonOptions));
var replyJson = Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(new
{
    submissionId = reply.SubmissionId,
    score = reply.Score,
    feedback = reply.Feedback,
    grader = reply.Grader
}, jsonOptions));
var reqPb = request.CalculateSize() + 5;
var replyPb = reply.CalculateSize() + 5;

Console.WriteLine();
Console.WriteLine("(2) So kich thuoc noi dung goi tin");
Console.WriteLine($"Yeu cau  : JSON {reqJson,4} | Protobuf {reqPb,4}");
Console.WriteLine($"Phan hoi : JSON {replyJson,4} | Protobuf {replyPb,4}");
Console.WriteLine($"Tong     : JSON {reqJson + replyJson,4} | Protobuf {reqPb + replyPb,4} ({(reqPb + replyPb) * 100 / (reqJson + replyJson)}%)");
Console.WriteLine($"Protobuf (hex, 24 byte dau): {Convert.ToHexString(request.ToByteArray())[..48]}...");

// (3) BT1: GetSubmissionHistory - unary tra danh sach (repeated)
Console.WriteLine();
Console.WriteLine("(3) BT1 GetSubmissionHistory");
try
{
    var history = await grading.GetSubmissionHistoryAsync(
        new HistoryRequest { StudentId = "SV001" }, deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"Lich su {history.StudentId}: {history.Records.Count} bai");
    foreach (var r in history.Records)
    {
        Console.WriteLine($"  bai {r.SubmissionId} (bai tap {r.AssignmentId}): {r.Score} diem luc {r.GradedAt}");
    }
}
catch (RpcException ex)
{
    Console.WriteLine($"Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
}

// student_id rong -> may chu tra InvalidArgument
try
{
    await grading.GetSubmissionHistoryAsync(new HistoryRequest { StudentId = "" });
}
catch (RpcException ex)
{
    Console.WriteLine($"student_id rong -> Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
}
