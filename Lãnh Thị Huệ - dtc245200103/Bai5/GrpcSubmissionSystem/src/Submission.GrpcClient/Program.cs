using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

if (args.Length > 0 && args[0] == "--bench")
{
    await BenchmarkRunner.RunAsync(
        args.Length > 1 ? args[1] : "http://localhost:5101",
        args.Length > 2 ? args[2] : "http://localhost:5102/api/grading");
    return;
}

var gradingUrl = args.Length > 0 ? args[0] : "http://localhost:5101";
using var channel = GrpcChannel.ForAddress(gradingUrl);
var client = new GradingService.GradingServiceClient(channel);
var request = new GradeSubmissionRequest
{
    SubmissionId = 2001, AssignmentId = 1, StudentId = "SV001",
    AnswerText = "gRPC dung hop dong .proto de tao client stub va server stub."
};
try
{
    var reply = await client.GradeSubmissionAsync(request, deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"GradeSubmission({reply.SubmissionId}) = {reply.Score}; {reply.Grader}");
    var history = await client.GetSubmissionHistoryAsync(new HistoryRequest { StudentId = request.StudentId });
    Console.WriteLine($"BT1 history {request.StudentId}: {history.Records.Count} bản ghi");
    var json = JsonSerializer.Serialize(new { submissionId=request.SubmissionId, assignmentId=request.AssignmentId,
        studentId=request.StudentId, answerText=request.AnswerText },
        new JsonSerializerOptions { Encoder=JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    Console.WriteLine($"Payload mẫu: JSON {Encoding.UTF8.GetByteCount(json)} B; Protobuf + gRPC frame {request.CalculateSize()+5} B.");

    const string watchId = "WATCH001";
    using (var stream = client.WatchSubmissions(new WatchRequest { StudentId=watchId },
        deadline: DateTime.UtcNow.AddSeconds(5)))
    {
        var pending = stream.ResponseStream.MoveNext();
        await Task.Delay(100);
        await client.GradeSubmissionAsync(new GradeSubmissionRequest { SubmissionId=3001, AssignmentId=1,
            StudentId=watchId, AnswerText="A new submission arrives while the client watches." });
        if (await pending) Console.WriteLine($"BT2 WatchSubmissions: nhận bài {stream.ResponseStream.Current.SubmissionId}");
    }

    var notify = new EduSubmit.Grpc.NotificationService.NotificationServiceClient(channel);
    using (var stream = notify.WatchNotifications(new WatchNotificationsRequest { StudentId="SV001" },
        deadline: DateTime.UtcNow.AddSeconds(5)))
    {
        var pending = stream.ResponseStream.MoveNext();
        await Task.Delay(100);
        var sent = await notify.SendNotificationAsync(new SendNotificationRequest {
            StudentId="SV001", Kind=(NotificationKind)1, Message="Bài nộp đã được chấm." });
        if (await pending) Console.WriteLine($"BT4 notification {sent.NotificationId}: {stream.ResponseStream.Current.Kind}");
    }
}
catch (RpcException ex)
{
    Console.WriteLine($"Lỗi gRPC: {ex.StatusCode} - {ex.Status.Detail}");
    Environment.ExitCode=1;
}
