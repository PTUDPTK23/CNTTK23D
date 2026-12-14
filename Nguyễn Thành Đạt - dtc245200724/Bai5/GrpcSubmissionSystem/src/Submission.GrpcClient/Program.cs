using System.Security.Cryptography;
using System.Text.Json;
using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

var address = args.FirstOrDefault() ?? "http://localhost:5101";
var student = args.Length > 1 ? args[1] : "dtc245200724";
using var channel = GrpcChannel.ForAddress(address);
var client = new GradingService.GradingServiceClient(channel);

var request = new GradeSubmissionRequest
{
    SubmissionId = RandomNumberGenerator.GetInt32(1_000_000, int.MaxValue),
    AssignmentId = 1,
    StudentId = student.Trim(),
    AnswerText = "gRPC dung Protobuf va hop dong chung giua API va dich vu cham."
};

try
{
    if (args.Length > 2 && args[2] == "watch")
    {
        await WatchAsync();
        return 0;
    }

    using var grading = client.GradeSubmissionAsync(request, deadline: DateTime.UtcNow.AddSeconds(3));
    var result = await grading.ResponseAsync;
    Console.WriteLine($"GradeSubmission({result.SubmissionId}): {result.Score} diem | {result.Grader}");

    WriteSize("Yeu cau", JsonSerializer.SerializeToUtf8Bytes(new
    {
        request.SubmissionId, request.AssignmentId, request.StudentId, request.AnswerText
    }, JsonSerializerOptions.Web).Length, request.CalculateSize());

    WriteSize("Phan hoi", JsonSerializer.SerializeToUtf8Bytes(new
    {
        result.SubmissionId, result.Score, result.Feedback, result.Grader
    }, JsonSerializerOptions.Web).Length, result.CalculateSize());

    using var history = client.GetSubmissionHistoryAsync(new HistoryRequest { StudentId = request.StudentId },
        deadline: DateTime.UtcNow.AddSeconds(3));
    var reply = await history.ResponseAsync;
    Console.WriteLine($"GetSubmissionHistory({reply.StudentId}): {reply.Records.Count} luot.");
    foreach (var record in reply.Records)
        Console.WriteLine($"{record.SubmissionId}: {record.Score} diem | {record.GradedAt}");

    if (!reply.Records.Any(record => record.SubmissionId == result.SubmissionId && record.Score == result.Score))
    {
        Console.Error.WriteLine("Lich su thieu luot nop vua cham.");
        return 1;
    }

    return 0;
}
catch (RpcException error)
{
    Console.Error.WriteLine($"gRPC {error.StatusCode}: {error.Status.Detail}");
    return 1;
}

static void WriteSize(string label, int jsonBytes, int protobufBytes) =>
    Console.WriteLine($"{label}: JSON {jsonBytes} B | Protobuf {protobufBytes} B | Protobuf + khung gRPC {protobufBytes + 5} B");

async Task WatchAsync()
{
    using var call = client.WatchSubmissions(new WatchRequest { StudentId = request.StudentId },
        deadline: DateTime.UtcNow.AddSeconds(10));
    try
    {
        await foreach (var record in call.ResponseStream.ReadAllAsync())
            Console.WriteLine($"[Watch] {record.StudentId}: luot {record.SubmissionId}, {record.Score} diem.");
    }
    catch (RpcException error) when (error.StatusCode == StatusCode.DeadlineExceeded)
    {
        Console.WriteLine("Da het 10 giay theo doi.");
    }
}
