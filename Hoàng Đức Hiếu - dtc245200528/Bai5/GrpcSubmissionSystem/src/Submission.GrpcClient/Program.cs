using System.Text;
using System.Text.Json;
using EduSubmit.Grpc;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;

// Goi THANG dich vu noi bo bang gRPC (khong qua REST) va do kich thuoc goi tin.
var gradingUrl = args.Length > 0 ? args[0] : "http://localhost:5101";

using var channel = GrpcChannel.ForAddress(gradingUrl);
var grading = new GradingService.GradingServiceClient(channel);

var request = new GradeSubmissionRequest
{
    SubmissionId = 1001,
    AssignmentId = 1,
    StudentId = "SV001",
    AnswerText = "gRPC dung hop dong .proto de tao client stub va server stub."
};

try
{
    Console.WriteLine($"(1) GradeSubmission toi {gradingUrl}");
    var reply = await grading.GradeSubmissionAsync(request, deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"    Bai {reply.SubmissionId}: {reply.Score} diem - {reply.Feedback} ({reply.Grader})");

    Console.WriteLine();
    Console.WriteLine("(2) So kich thuoc noi dung goi tin (byte)");
    PrintSize("Yeu cau ", JsonSize(new
    {
        submissionId = request.SubmissionId,
        assignmentId = request.AssignmentId,
        studentId = request.StudentId,
        answerText = request.AnswerText
    }), GrpcSize(request));
    PrintSize("Phan hoi", JsonSize(new
    {
        submissionId = reply.SubmissionId,
        score = reply.Score,
        feedback = reply.Feedback,
        grader = reply.Grader
    }), GrpcSize(reply));
    Console.WriteLine($"    Protobuf (hex) : {Convert.ToHexString(request.ToByteArray())[..40]}...");

    Console.WriteLine();
    Console.WriteLine("(3) BT1 - GetSubmissionHistory(SV001)");
    var history = await grading.GetSubmissionHistoryAsync(
        new HistoryRequest { StudentId = "SV001" }, deadline: DateTime.UtcNow.AddSeconds(3));
    foreach (var r in history.Records)
        Console.WriteLine($"    bai {r.SubmissionId} (bai tap {r.AssignmentId}): {r.Score} diem luc {r.GradedAt}");

    try
    {
        await grading.GetSubmissionHistoryAsync(
            new HistoryRequest(), deadline: DateTime.UtcNow.AddSeconds(3));
    }
    catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
    {
        Console.WriteLine($"    student_id rong -> Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
    }
    return 0;
}
catch (RpcException ex)
{
    Console.WriteLine($"    Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
    return 1;
}

static int JsonSize(object value) => Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(value));

// Moi thong diep gRPC co 5 byte khung (1 byte co nen + 4 byte do dai) truoc noi dung Protobuf.
static int GrpcSize(IMessage message) => message.CalculateSize() + 5;

static void PrintSize(string label, int json, int protobuf) =>
    Console.WriteLine($"    {label} : JSON {json} | Protobuf {protobuf} ({100.0 * protobuf / json:F0}%)");
