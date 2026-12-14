using System.Text;
using System.Text.Json;
using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);
var gradingUrl = args.FirstOrDefault() ?? "http://localhost:5101";
using var channel = GrpcChannel.ForAddress(gradingUrl);
var client = new GradingService.GradingServiceClient(channel);
const string answer = "gRPC dung hop dong .proto de tao client stub va server stub.";
var request = new GradeSubmissionRequest
{
    SubmissionId = 1001,
    AssignmentId = 1,
    StudentId = "SV001",
    AnswerText = answer
};

Console.WriteLine($"Da ket noi truc tiep den Grading.GrpcService tai {gradingUrl}.");
var result = await client.GradeSubmissionAsync(request, deadline: DateTime.UtcNow.AddSeconds(3));
Console.WriteLine($"GradeSubmission({result.SubmissionId}) -> score={result.Score}, grader={result.Grader}");
Console.WriteLine(result.Feedback);

var history = await client.GetSubmissionHistoryAsync(new HistoryRequest { StudentId = request.StudentId },
    deadline: DateTime.UtcNow.AddSeconds(3));
Console.WriteLine($"GetSubmissionHistory({history.StudentId}) -> {history.Records.Count} record(s)");
foreach (var record in history.Records)
    Console.WriteLine($"  #{record.SubmissionId}: assignment={record.AssignmentId}, score={record.Score}, at={record.GradedAt}");

var json = JsonSerializer.Serialize(new
{
    submissionId = 1001,
    assignmentId = request.AssignmentId,
    studentId = request.StudentId,
    answerText = request.AnswerText
});
var jsonBytes = Encoding.UTF8.GetByteCount(json);
var protobufBytesWithFrame = request.CalculateSize() + 5;
Console.WriteLine($"Yeu cau: JSON {jsonBytes} B | Protobuf {protobufBytesWithFrame} B (gom 5 B khung gRPC)");
Console.WriteLine($"JSON: {json}");
