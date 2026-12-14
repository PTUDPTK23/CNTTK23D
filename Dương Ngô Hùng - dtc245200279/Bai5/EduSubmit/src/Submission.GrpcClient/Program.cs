using System.Text;
using System.Text.Json;
using EduSubmit.Grpc;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;

var gradingUrl = args.Length > 0 ? args[0] : "http://localhost:5101";
const string answer = "gRPC dung hop dong .proto de tao client stub va server stub.";

using var channel = GrpcChannel.ForAddress(gradingUrl);
var grading = new GradingService.GradingServiceClient(channel);
Console.WriteLine($"(1) Goi gRPC truc tiep toi Grading.GrpcService tai {gradingUrl}");

var req = new GradeSubmissionRequest { SubmissionId = 5001, AssignmentId = 1, StudentId = "SV001", AnswerText = answer };
GradeSubmissionReply reply;
try
{
    reply = await grading.GradeSubmissionAsync(req, deadline: DateTime.UtcNow.AddSeconds(3));
}
catch (RpcException ex)
{
    Console.WriteLine($"Loi gRPC {ex.StatusCode}: {ex.Status.Detail}");
    return;
}
Console.WriteLine($"    bai {reply.SubmissionId}: {reply.Score} diem - {reply.Feedback} ({reply.Grader})");

// (2) Cùng nội dung viết theo JSON (như REST) để so kích thước.
var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
var reqJson = JsonSerializer.Serialize(new { req.SubmissionId, req.AssignmentId, req.StudentId, req.AnswerText }, json);
var replyJson = JsonSerializer.Serialize(new { reply.SubmissionId, reply.Score, reply.Feedback, reply.Grader }, json);
Console.WriteLine("\n(2) Cung mot bai nop viet bang JSON:");
Console.WriteLine($"    {reqJson}");

// gRPC gửi thêm 5 byte khung (1 byte nén + 4 byte độ dài) trước nội dung Protobuf.
int Pb(IMessage m) => m.CalculateSize() + 5;
int Js(string s) => Encoding.UTF8.GetByteCount(s);
Console.WriteLine("\n(3) So kich thuoc noi dung goi tin");
Console.WriteLine($"    Yeu cau  : JSON {Js(reqJson),4} | Protobuf {Pb(req),4}");
Console.WriteLine($"    Phan hoi : JSON {Js(replyJson),4} | Protobuf {Pb(reply),4}");
Console.WriteLine($"    Tong     : JSON {Js(reqJson) + Js(replyJson),4} | Protobuf {Pb(req) + Pb(reply),4}");
Console.WriteLine($"    Protobuf / JSON (yeu cau): {100 * Pb(req) / Js(reqJson)}%");

Console.WriteLine("\n(4) Yeu cau dang Protobuf (hex), khong co ten truong:");
Console.WriteLine($"    {Convert.ToHexString(req.ToByteArray())}");

// (5) BT1: lịch sử chấm của SV001 (gồm các bài nộp qua REST ở cổng 5000 và bài 5001 vừa gọi trực tiếp).
Console.WriteLine("\n(5) BT1 - GetSubmissionHistory(SV001):");
var history = await grading.GetSubmissionHistoryAsync(new HistoryRequest { StudentId = "SV001" });
foreach (var r in history.Records)
    Console.WriteLine($"    bai {r.SubmissionId} (bai tap {r.AssignmentId}): {r.Score,2} diem luc {r.GradedAt}");
try { await grading.GetSubmissionHistoryAsync(new HistoryRequest { StudentId = "" }); }
catch (RpcException ex) { Console.WriteLine($"    student_id rong -> {ex.StatusCode}: {ex.Status.Detail}"); }
