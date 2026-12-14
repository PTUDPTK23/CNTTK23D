using Google.Protobuf;
using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using EduSubmit.Grpc;
using Grpc.Net.Client;

const string gradingUrl = "http://localhost:5101";
const string apiUrl = "http://localhost:5000";
const int numberOfRuns = 100;

var answer =
    "gRPC dung hop dong .proto de tao client stub va server stub.";

var jsonOptions = new JsonSerializerOptions(
    JsonSerializerDefaults.Web);

var requestJson = new
{
    submissionId = 1001,
    assignmentId = 1,
    studentId = "SV001",
    answerText = answer
};

var request = new GradeSubmissionRequest
{
    SubmissionId = 1001,
    AssignmentId = 1,
    StudentId = "SV001",
    AnswerText = answer
};

// Đo kích thước yêu cầu
var jsonRequestBytes =
    JsonSerializer.SerializeToUtf8Bytes(requestJson, jsonOptions);

var protobufRequestBytes = request.CalculateSize() + 5;

using var channel = GrpcChannel.ForAddress(gradingUrl);
var grading = new GradingService.GradingServiceClient(channel);

using var http = new HttpClient();

var restBody = JsonSerializer.Serialize(
    new
    {
        assignmentId = 1,
        studentId = "SV001",
        answerText = answer
    },
    jsonOptions);

// Gọi thử để lấy phản hồi
var reply = await grading.GradeSubmissionAsync(request);

// Đo kích thước phản hồi
var jsonReply = new
{
    submissionId = reply.SubmissionId,
    score = reply.Score,
    feedback = reply.Feedback,
    grader = reply.Grader
};

var jsonResponseBytes =
    JsonSerializer.SerializeToUtf8Bytes(jsonReply, jsonOptions);

var protobufResponseBytes = reply.CalculateSize() + 5;

Console.WriteLine("=== SO SANH KICH THUOC ===");
Console.WriteLine(
    $"Yeu cau  : JSON {jsonRequestBytes.Length} | Protobuf {protobufRequestBytes}");

Console.WriteLine(
    $"Phan hoi : JSON {jsonResponseBytes.Length} | Protobuf {protobufResponseBytes}");

Console.WriteLine(
    $"Tong     : JSON {jsonRequestBytes.Length + jsonResponseBytes.Length} | " +
    $"Protobuf {protobufRequestBytes + protobufResponseBytes}");

Console.WriteLine();
Console.WriteLine("Protobuf (hex):");
Console.WriteLine(Convert.ToHexString(request.ToByteArray()));

Console.WriteLine();
Console.WriteLine("=== DO THOI GIAN 100 LAN ===");

// Khởi động thử trước khi đo
await grading.GradeSubmissionAsync(request);

var restTestBody = new StringContent(
    restBody,
    Encoding.UTF8,
    "application/json");

await (await http.PostAsync(
    $"{apiUrl}/api/submissions", restTestBody)).Content.ReadAsStringAsync();

// Đo REST/JSON
var restWatch = Stopwatch.StartNew();

for (var i = 0; i < numberOfRuns; i++)
{
    using var content = new StringContent(
        restBody,
        Encoding.UTF8,
        "application/json");

    using var response = await http.PostAsync(
        $"{apiUrl}/api/submissions", content);

    response.EnsureSuccessStatusCode();
}

restWatch.Stop();

// Đo gRPC trực tiếp
var grpcWatch = Stopwatch.StartNew();

for (var i = 0; i < numberOfRuns; i++)
{
    await grading.GradeSubmissionAsync(request);
}

grpcWatch.Stop();

Console.WriteLine(
    $"REST/JSON : {restWatch.ElapsedMilliseconds} ms");

Console.WriteLine(
    $"gRPC      : {grpcWatch.ElapsedMilliseconds} ms");

Console.WriteLine();
Console.WriteLine("Hoan tat do kich thuoc va thoi gian.");
