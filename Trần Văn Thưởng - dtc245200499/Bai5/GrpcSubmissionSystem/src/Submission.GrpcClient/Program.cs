using EduSubmit.Grpc;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;
using System.Text.Json;

AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);
var gradingUrl = args.FirstOrDefault() ?? "http://localhost:5101";
var studentId = args.Skip(1).FirstOrDefault() ?? "SV001";
const string answer = "gRPC dung hop dong .proto de tao client stub va server stub.";
using var channel = GrpcChannel.ForAddress(gradingUrl);
var client = new EduSubmit.Grpc.GradingService.GradingServiceClient(channel);

var request = new GradeSubmissionRequest
{
    SubmissionId = 1001,
    AssignmentId = 1,
    StudentId = studentId,
    AnswerText = answer
};
var reply = await client.GradeSubmissionAsync(request, deadline: DateTime.UtcNow.AddSeconds(3));
Console.WriteLine($"GradeSubmission({request.SubmissionId}) -> {reply.Score} diem; {reply.Grader}");

var history = await client.GetSubmissionHistoryAsync(new HistoryRequest { StudentId = studentId });
Console.WriteLine($"GetSubmissionHistory({studentId}) -> {history.Records.Count} bai");
foreach (var record in history.Records)
    Console.WriteLine($"  bai {record.SubmissionId}: {record.Score} diem, {record.Feedback}, {record.GradedAt}");

try { await client.GetSubmissionHistoryAsync(new HistoryRequest { StudentId = "" }); }
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{ Console.WriteLine($"student_id rong -> {ex.StatusCode}: {ex.Status.Detail}"); }

var jsonRequest = JsonSerializer.SerializeToUtf8Bytes(new
{
    submissionId = request.SubmissionId,
    assignmentId = request.AssignmentId,
    studentId = request.StudentId,
    answerText = request.AnswerText
});
var protobufRequestBytes = request.CalculateSize() + 5; // Khung gRPC 5 byte + Protobuf
var jsonReply = JsonSerializer.SerializeToUtf8Bytes(new
{
    submissionId = reply.SubmissionId,
    score = reply.Score,
    feedback = reply.Feedback,
    grader = reply.Grader
});
var protobufReplyBytes = reply.CalculateSize() + 5;
Console.WriteLine("So kich thuoc noi dung goi tin");
Console.WriteLine($"Yeu cau  : JSON {jsonRequest.Length} | Protobuf {protobufRequestBytes}");
Console.WriteLine($"Phan hoi : JSON {jsonReply.Length} | Protobuf {protobufReplyBytes}");
Console.WriteLine($"Tong     : JSON {jsonRequest.Length + jsonReply.Length} | Protobuf {protobufRequestBytes + protobufReplyBytes}");

if (args.Contains("--watch", StringComparer.Ordinal))
{
    using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    using var call = client.WatchSubmissions(new WatchRequest { StudentId = studentId }, cancellationToken: cancellation.Token);
    try
    {
        await foreach (var record in call.ResponseStream.ReadAllAsync())
            Console.WriteLine($"[luong] bai {record.SubmissionId} cua {record.StudentId}: {record.Score} diem");
    }
    catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled)
    { Console.WriteLine("Da huy luong theo yeu cau."); }
}
