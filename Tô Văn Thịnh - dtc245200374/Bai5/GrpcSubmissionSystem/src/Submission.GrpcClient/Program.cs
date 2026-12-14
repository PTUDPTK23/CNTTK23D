using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using EduSubmit.Grpc;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;

var gradingUrl = args.Length > 0 ? args[0] : "http://localhost:5101";
var apiUrl = args.Length > 1 ? args[1] : "http://localhost:5000";
using var channel = GrpcChannel.ForAddress(gradingUrl);
var grading = new GradingService.GradingServiceClient(channel);
using var http = new HttpClient { BaseAddress = new Uri(apiUrl) };
const string studentId = "SV001";
const string answer = "gRPC dung hop dong .proto de tao client stub va server stub.";

var request = new GradeSubmissionRequest
{
    SubmissionId = 9001,
    AssignmentId = 1,
    StudentId = "SV003",
    AnswerText = answer
};
var reply = await grading.GradeSubmissionAsync(request, deadline: DateTime.UtcNow.AddSeconds(3));
Console.WriteLine($"gRPC :5101 GradeSubmission -> bai {reply.SubmissionId}, {reply.Score} diem, {reply.Grader}");

var requestJson = JsonSerializer.Serialize(new
{
    submissionId = request.SubmissionId,
    assignmentId = request.AssignmentId,
    studentId = request.StudentId,
    answerText = request.AnswerText
});
var replyJson = JsonSerializer.Serialize(new
{
    submissionId = reply.SubmissionId,
    score = reply.Score,
    feedback = reply.Feedback,
    grader = reply.Grader
});
var jsonRequestSize = Encoding.UTF8.GetByteCount(requestJson);
var jsonReplySize = Encoding.UTF8.GetByteCount(replyJson);
var grpcRequestSize = request.CalculateSize() + 5;
var grpcReplySize = reply.CalculateSize() + 5;
Console.WriteLine($"Yeu cau: JSON {jsonRequestSize} B | gRPC {grpcRequestSize} B");
Console.WriteLine($"Phan hoi: JSON {jsonReplySize} B | gRPC {grpcReplySize} B");
Console.WriteLine($"Tong: JSON {jsonRequestSize + jsonReplySize} B | gRPC {grpcRequestSize + grpcReplySize} B");

Console.WriteLine($"BT2 WatchSubmissions({studentId})");
var streamed = new List<int>();
using (var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
using (var watch = grading.WatchSubmissions(new WatchRequest { StudentId = studentId },
    cancellationToken: cancellation.Token))
{
    await watch.ResponseHeadersAsync;
    var firstId = await Submit(studentId, "Bai nop ngan vua phai.");
    await Submit("SV002", answer);
    var lastId = await Submit(studentId, string.Concat(answer, " May chu xu ly va tra ket qua."));
    for (var i = 0; i < 2 && await watch.ResponseStream.MoveNext(cancellation.Token); i++)
    {
        var record = watch.ResponseStream.Current;
        streamed.Add(record.SubmissionId);
        Console.WriteLine($"[Luong] bai {record.SubmissionId} cua {record.StudentId}: {record.Score} diem");
    }

    if (!streamed.SequenceEqual(new[] { firstId, lastId }))
        throw new InvalidOperationException("Luong khong dung hai bai cua SV001.");

    cancellation.Cancel();
    try
    {
        await watch.ResponseStream.MoveNext();
    }
    catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled)
    {
        Console.WriteLine($"Luong nhan {streamed.Count} su kien, da huy: {ex.StatusCode}");
    }
}

var history = await grading.GetSubmissionHistoryAsync(new HistoryRequest { StudentId = studentId },
    deadline: DateTime.UtcNow.AddSeconds(3));
Console.WriteLine($"BT1 GetSubmissionHistory({history.StudentId}): " +
    string.Join(" | ", history.Records.Select(record => $"bai {record.SubmissionId}: {record.Score} diem")));

try
{
    await grading.GetSubmissionHistoryAsync(new HistoryRequest(), deadline: DateTime.UtcNow.AddSeconds(3));
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"student_id rong -> {ex.StatusCode}");
}

async Task<int> Submit(string student, string answerText)
{
    using var response = await http.PostAsJsonAsync("/api/submissions",
        new { assignmentId = 1, studentId = student, answerText });
    response.EnsureSuccessStatusCode();
    var result = await response.Content.ReadFromJsonAsync<SubmissionResult>()
        ?? throw new InvalidOperationException("Thieu ket qua cham bai.");
    Console.WriteLine($"REST POST :5000 ({student}) -> {(int)response.StatusCode}, bai {result.SubmissionId}: {result.Score} diem");
    return result.SubmissionId;
}

record SubmissionResult(int SubmissionId, int Score, string Feedback, string Grader);
