using System.Text;
using System.Text.Json;
using EduSubmit.Grpc;
using Google.Protobuf;
using Grpc.Net.Client;

var gradingUrl = args.Length > 0 ? args[0] : "http://localhost:5101";
var answer = "gRPC dung hop dong .proto de tao client stub va server stub.";

// 1. Gọi gRPC trực tiếp tới Grading.GrpcService
using var channel = GrpcChannel.ForAddress(gradingUrl);
var grading = new GradingService.GradingServiceClient(channel);

var req = new GradeSubmissionRequest {
    SubmissionId = 1001,
    AssignmentId = 1,
    StudentId = "SV001",
    AnswerText = answer
};

var reply = await grading.GradeSubmissionAsync(req);

Console.WriteLine($"Ket qua cham truc tiep: Score = {reply.Score}, Grader = {reply.Grader}");
Console.WriteLine();

// 2. Đo và so sánh kích thước nội dung gói tin (5 byte khung gRPC + nội dung Protobuf)
var pbReqBytes = req.CalculateSize() + 5;
var jsReqBytes = Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(new {
    submissionId = req.SubmissionId,
    assignmentId = req.AssignmentId,
    studentId = req.StudentId,
    answerText = req.AnswerText
}));

var pbReplyBytes = reply.CalculateSize() + 5;
var jsReplyBytes = Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(new {
    submissionId = reply.SubmissionId,
    score = reply.Score,
    feedback = reply.Feedback,
    grader = reply.Grader
}));

Console.WriteLine("(3) So kich thuoc noi dung goi tin");
Console.WriteLine($"Yeu cau : JSON {jsReqBytes,4} | Protobuf {pbReqBytes,4}");
Console.WriteLine($"Phan hoi: JSON {jsReplyBytes,4} | Protobuf {pbReplyBytes,4}");
Console.WriteLine($"Tong    : JSON {jsReqBytes + jsReplyBytes,4} | Protobuf {pbReqBytes + pbReplyBytes,4}");
Console.WriteLine();

// 3. In chuỗi byte Protobuf dạng Hex
var hex = Convert.ToHexString(req.ToByteArray());
Console.WriteLine("Protobuf (hex):");
Console.WriteLine(hex.Length > 32 ? hex[..32] + "..." : hex);
