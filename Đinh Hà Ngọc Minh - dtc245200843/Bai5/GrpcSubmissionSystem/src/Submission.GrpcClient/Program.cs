using System.Text.Json;
using EduSubmit.Grpc;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;

var address = args.FirstOrDefault() ?? "http://localhost:5101";
var student = args.Length > 1 ? args[1] : "dtc245200843";
using var channel = GrpcChannel.ForAddress(address);
var grading = new GradingService.GradingServiceClient(channel);

try
{
    if (args.Length > 2 && args[2] == "watch")
    {
        using var stream = grading.WatchSubmissions(new() { StudentId = student },
            deadline: DateTime.UtcNow.AddSeconds(10));
        try
        {
            await foreach (var record in stream.ResponseStream.ReadAllAsync())
                Console.WriteLine($"[Luong] {record.StudentId}: bai {record.SubmissionId}, {record.Score} diem.");
        }
        catch (RpcException error) when (error.StatusCode == StatusCode.DeadlineExceeded)
        {
            Console.WriteLine("Ket thuc cua so theo doi 10 giay.");
        }

        return 0;
    }

    var request = new GradeSubmissionRequest
    {
        SubmissionId = Random.Shared.Next(1_000_000, int.MaxValue),
        AssignmentId = 1,
        StudentId = student,
        AnswerText = "gRPC dung hop dong .proto de tao client stub va server stub."
    };
    using var call = grading.GradeSubmissionAsync(request, deadline: DateTime.UtcNow.AddSeconds(3));
    var reply = await call.ResponseAsync;
    Console.WriteLine($"GradeSubmission: bai {reply.SubmissionId}, {reply.Score} diem, {reply.Grader}");
    Console.WriteLine(reply.Feedback);

    var requestJson = JsonSerializer.SerializeToUtf8Bytes(
        new { request.SubmissionId, request.AssignmentId, request.StudentId, request.AnswerText },
        JsonSerializerOptions.Web).Length;
    var replyJson = JsonSerializer.SerializeToUtf8Bytes(
        new { reply.SubmissionId, reply.Score, reply.Feedback, reply.Grader },
        JsonSerializerOptions.Web).Length;
    Console.WriteLine($"Yeu cau: JSON {requestJson} B | Protobuf {request.CalculateSize()} B | Protobuf + khung {request.CalculateSize() + 5} B");
    Console.WriteLine($"Phan hoi: JSON {replyJson} B | Protobuf {reply.CalculateSize()} B | Protobuf + khung {reply.CalculateSize() + 5} B");
    Console.WriteLine($"Protobuf hex: {Convert.ToHexString(request.ToByteArray())}");

    using var historyCall = grading.GetSubmissionHistoryAsync(new() { StudentId = student },
        deadline: DateTime.UtcNow.AddSeconds(3));
    var history = await historyCall.ResponseAsync;
    Console.WriteLine($"GetSubmissionHistory({history.StudentId}): {history.Records.Count} luot.");
    foreach (var record in history.Records)
        Console.WriteLine($"  Bai {record.SubmissionId}, bai tap {record.AssignmentId}: {record.Score} diem.");
    if (!history.Records.Any(record => record.SubmissionId == request.SubmissionId && record.Score == reply.Score))
    {
        Console.Error.WriteLine("Khong tim thay luot vua cham trong lich su.");
        return 1;
    }

    return 0;
}
catch (RpcException error)
{
    Console.Error.WriteLine($"Loi RPC: {error.StatusCode} - {error.Status.Detail}");
    return 1;
}
