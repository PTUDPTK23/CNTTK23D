using System.Text;
using System.Text.Json;
using EduSubmit.Grpc;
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

// 1. Gọi chấm bài gRPC trực tiếp
var reply = await grading.GradeSubmissionAsync(req);
Console.WriteLine($"Ket qua cham: ID={reply.SubmissionId}, Score={reply.Score}, Grader={reply.Grader}\n");

// 2. Đo kích thước JSON vs Protobuf (Slide 58)
var pbReqBytes = req.CalculateSize() + 5;
var jsonReqStr = JsonSerializer.Serialize(new
{
    submissionId = req.SubmissionId,
    assignmentId = req.AssignmentId,
    studentId = req.StudentId,
    answerText = req.AnswerText
});
var jsReqBytes = Encoding.UTF8.GetByteCount(jsonReqStr);

var pbRepBytes = reply.CalculateSize() + 5;
var jsonRepStr = JsonSerializer.Serialize(new
{
    submissionId = reply.SubmissionId,
    score = reply.Score,
    feedback = reply.Feedback,
    grader = reply.Grader
});
var jsRepBytes = Encoding.UTF8.GetByteCount(jsonRepStr);

Console.WriteLine("=== SO KICH THUOC NOI DUNG GOI TIN ===");
Console.WriteLine($"Yeu cau : JSON {jsReqBytes} B | Protobuf {pbReqBytes} B");
Console.WriteLine($"Phan hoi: JSON {jsRepBytes} B | Protobuf {pbRepBytes} B");
Console.WriteLine($"Tong    : JSON {jsReqBytes + jsRepBytes} B | Protobuf {pbReqBytes + pbRepBytes} B");
Console.WriteLine($"Protobuf (hex): {Convert.ToHexString(Google.Protobuf.MessageExtensions.ToByteArray(req))}\n");

// 3. Kiểm tra BT1: GetSubmissionHistory
Console.WriteLine("=== KIEM TRA BT1: GET SUBMISSION HISTORY (SV001) ===");
var history = await grading.GetSubmissionHistoryAsync(new HistoryRequest { StudentId = "SV001" });
foreach (var r in history.Records)
{
    Console.WriteLine($"  Bai {r.SubmissionId}: {r.Score} diem - {r.Feedback} (luc {r.GradedAt})");
}

try
{
    await grading.GetSubmissionHistoryAsync(new HistoryRequest { StudentId = "" });
}
catch (RpcException ex)
{
    Console.WriteLine($"  student_id rong -> {ex.StatusCode}: {ex.Status.Detail}");
}