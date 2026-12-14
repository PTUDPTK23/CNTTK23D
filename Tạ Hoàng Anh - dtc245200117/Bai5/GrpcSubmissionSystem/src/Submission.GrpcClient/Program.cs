using System.Text.Json;
using EduSubmit.Grpc;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;

var historyMode = args.FirstOrDefault() == "history";
var gradingUrl = args.ElementAtOrDefault(historyMode ? 2 : 0) ?? "http://localhost:5101";
using var channel = GrpcChannel.ForAddress(gradingUrl);
var grading = new GradingService.GradingServiceClient(channel);

try
{
    if (historyMode)
    {
        var studentId = args.ElementAtOrDefault(1) ?? "";
        var history = await grading.GetSubmissionHistoryAsync(
            new HistoryRequest { StudentId = studentId },
            deadline: DateTime.UtcNow.AddSeconds(3));

        Console.WriteLine($"Lich su {history.StudentId}: {history.Records.Count} bai nop");
        foreach (var record in history.Records)
        {
            Console.WriteLine($"Bai nop {record.SubmissionId}, bai tap {record.AssignmentId}: {record.Score} diem, {record.GradedAt}");
        }

        return;
    }

    var request = new GradeSubmissionRequest
    {
        SubmissionId = 1001,
        AssignmentId = 1,
        StudentId = "SV001",
        AnswerText = "gRPC dung hop dong .proto de tao client stub va server stub."
    };
    var reply = await grading.GradeSubmissionAsync(request, deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"gRPC {gradingUrl}: bai {reply.SubmissionId}, {reply.Score} diem ({reply.Grader})");

    var requestJson = JsonSerializer.SerializeToUtf8Bytes(new
    {
        submissionId = request.SubmissionId,
        assignmentId = request.AssignmentId,
        studentId = request.StudentId,
        answerText = request.AnswerText
    }).Length;
    var replyJson = JsonSerializer.SerializeToUtf8Bytes(new
    {
        submissionId = reply.SubmissionId,
        score = reply.Score,
        feedback = reply.Feedback,
        grader = reply.Grader
    }).Length;

    const int grpcFrameSize = 5;
    var requestGrpc = request.CalculateSize() + grpcFrameSize;
    var replyGrpc = reply.CalculateSize() + grpcFrameSize;

    Console.WriteLine($"Yeu cau : JSON {requestJson} B | Protobuf + khung {requestGrpc} B");
    Console.WriteLine($"Phan hoi: JSON {replyJson} B | Protobuf + khung {replyGrpc} B");
    Console.WriteLine($"Tong    : JSON {requestJson + replyJson} B | Protobuf + khung {requestGrpc + replyGrpc} B");
    Console.WriteLine($"Protobuf (hex): {Convert.ToHexString(request.ToByteArray())}");
}
catch (RpcException ex)
{
    Console.Error.WriteLine($"gRPC {ex.StatusCode}: {ex.Status.Detail}");
    Environment.ExitCode = 1;
}
