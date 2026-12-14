using System.Text;
using System.Text.Json;
using EduSubmit.Grpc;
using Google.Protobuf;
using Grpc.Net.Client;

var gradingUrl = args.Length > 0 ? args[0] : "http://localhost:5101";

using var channel = GrpcChannel.ForAddress(gradingUrl);
var gradingClient = new EduSubmit.Grpc.GradingService.GradingServiceClient(channel);

var request = new GradeSubmissionRequest
{
    SubmissionId = 1001,
    AssignmentId = 1,
    StudentId = "SV001",
    AnswerText = "gRPC dung hop dong .proto de tao client stub va server stub."
};

Console.WriteLine($"Dang goi truc tiep gRPC toi {gradingUrl}...");
var reply = await gradingClient.GradeSubmissionAsync(request);

Console.WriteLine($"Ket qua: SubmissionId={reply.SubmissionId}, Score={reply.Score}, Grader={reply.Grader}");
Console.WriteLine($"Feedback: {reply.Feedback}");

// So sanh kich thuoc yeu cau va phan hoi (JSON vs Protobuf + 5 byte khung gRPC)
var reqJson = JsonSerializer.Serialize(new
{
    submissionId = request.SubmissionId,
    assignmentId = request.AssignmentId,
    studentId = request.StudentId,
    answerText = request.AnswerText
});
var reqJsonBytes = Encoding.UTF8.GetByteCount(reqJson);
var reqPbBytes = request.CalculateSize() + 5;

var repJson = JsonSerializer.Serialize(new
{
    submissionId = reply.SubmissionId,
    score = reply.Score,
    feedback = reply.Feedback,
    grader = reply.Grader
});
var repJsonBytes = Encoding.UTF8.GetByteCount(repJson);
var repPbBytes = reply.CalculateSize() + 5;

var totalJson = reqJsonBytes + repJsonBytes;
var totalPb = reqPbBytes + repPbBytes;

Console.WriteLine("\n--- So kich thuoc noi dung goi tin ---");
Console.WriteLine($"Yeu cau  : JSON {reqJsonBytes} byte | Protobuf {reqPbBytes} byte");
Console.WriteLine($"Phan hoi : JSON {repJsonBytes} byte | Protobuf {repPbBytes} byte");
Console.WriteLine($"Tong     : JSON {totalJson} byte | Protobuf {totalPb} byte");
Console.WriteLine($"Protobuf request (hex): {Convert.ToHexString(request.ToByteArray())}");
var historyReply = await gradingClient.GetSubmissionHistoryAsync(new GetSubmissionHistoryRequest
{
    StudentId = request.StudentId
});

Console.WriteLine($"\n--- Lich su bai nop cua {historyReply.StudentId} ({historyReply.Items.Count} ban ghi) ---");
foreach (var item in historyReply.Items)
{
    Console.WriteLine($"- SubmissionId={item.SubmissionId}, AssignmentId={item.AssignmentId}, Score={item.Score}, Grader={item.Grader}");
}