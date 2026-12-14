using System.Text;
using System.Text.Json;
using EduSubmit.Grpc;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;

var gradingUrl = args.Length > 0 ? args[0] : "http://localhost:5101";
var answer = args.Length > 1
    ? args[1]
    : "gRPC dung hop dong .proto de tao client stub va server stub.";

using var channel = GrpcChannel.ForAddress(gradingUrl);
var grader = new GradingService.GradingServiceClient(channel);
var request = new GradeSubmissionRequest
{
    SubmissionId = 1001,
    AssignmentId = 1,
    StudentId = "SV001",
    AnswerText = answer
};

try
{
    var reply = await grader.GradeSubmissionAsync(request, deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"Bai {reply.SubmissionId}: {reply.Score} diem");
    Console.WriteLine($"Nhan xet: {reply.Feedback}");
    Console.WriteLine($"Dich vu: {reply.Grader}");

    var requestJson = JsonSize(new { request.SubmissionId, request.AssignmentId, request.StudentId, request.AnswerText });
    var replyJson = JsonSize(new { reply.SubmissionId, reply.Score, reply.Feedback, reply.Grader });
    const int grpcFrameBytes = 5;
    var requestGrpc = request.CalculateSize() + grpcFrameBytes;
    var replyGrpc = reply.CalculateSize() + grpcFrameBytes;

    Console.WriteLine("So kich thuoc noi dung (byte, chua tinh header HTTP):");
    Console.WriteLine($"Yeu cau  : JSON {requestJson} | Protobuf + khung gRPC {requestGrpc}");
    Console.WriteLine($"Phan hoi : JSON {replyJson} | Protobuf + khung gRPC {replyGrpc}");
    Console.WriteLine($"Tong     : JSON {requestJson + replyJson} | Protobuf + khung gRPC {requestGrpc + replyGrpc}");
    Console.WriteLine($"Protobuf request (hex): {Convert.ToHexString(request.ToByteArray())}");
    return 0;
}
catch (RpcException ex)
{
    Console.Error.WriteLine($"Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
    return 1;
}

static int JsonSize<T>(T value)
    => Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(value));
