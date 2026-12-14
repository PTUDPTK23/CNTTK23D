using System.Text.Json;
using EduSubmit.Grpc;
using Grpc.Core;

namespace Submission.GrpcClient;

public sealed class SubmissionGrpcClient(GradingService.GradingServiceClient client)
{
    private static readonly string SampleAnswer =
        "gRPC dung hop dong .proto de tao client stub va server stub.";

    public async Task GradeAsync()
    {
        var request = new GradeSubmissionRequest
        {
            SubmissionId = 1001,
            AssignmentId = 1,
            StudentId = "SV001",
            AnswerText = SampleAnswer
        };

        var json = JsonSerializer.SerializeToUtf8Bytes(new
        {
            submissionId = request.SubmissionId,
            assignmentId = request.AssignmentId,
            studentId = request.StudentId,
            answerText = request.AnswerText
        });
        var protobuf = request.CalculateSize();

        Console.WriteLine($"Noi dung goi: JSON {json.Length} byte | Protobuf {protobuf} byte");
        Console.WriteLine($"Khung gRPC gom 5 byte tien to: {protobuf + 5} byte");

        var reply = await client.GradeSubmissionAsync(
            request,
            deadline: DateTime.UtcNow.AddSeconds(3));

        Console.WriteLine($"gRPC GradeSubmission: bai {reply.SubmissionId}, {reply.Score} diem");
        Console.WriteLine($"Feedback: {reply.Feedback}");
        Console.WriteLine($"Grader: {reply.Grader}");
        await ShowHistoryAsync(request.StudentId);
    }

    public async Task ShowHistoryAsync(string studentId)
    {
        var reply = await client.GetSubmissionHistoryAsync(
            new HistoryRequest { StudentId = studentId },
            deadline: DateTime.UtcNow.AddSeconds(3));

        Console.WriteLine($"GetSubmissionHistory({reply.StudentId}): {reply.Records.Count} bai");
        foreach (var record in reply.Records)
        {
            Console.WriteLine(
                $"  bai {record.SubmissionId}, bai tap {record.AssignmentId}, " +
                $"{record.Score} diem, luc {record.GradedAt}");
        }
    }

    public async Task WatchAsync(string studentId)
    {
        using var cancellation = new CancellationTokenSource();
        ConsoleCancelEventHandler cancelHandler = (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cancellation.Cancel();
        };
        Console.CancelKeyPress += cancelHandler;

        Console.WriteLine($"Dang theo doi bai cham cua {studentId}; nhan Ctrl+C de dung.");
        using var call = client.WatchSubmissions(
            new WatchRequest { StudentId = studentId },
            cancellationToken: cancellation.Token);

        try
        {
            await foreach (var record in call.ResponseStream.ReadAllAsync(cancellation.Token))
            {
                Console.WriteLine(
                    $"[luong] bai {record.SubmissionId} cua {record.StudentId}: " +
                    $"{record.Score} diem luc {record.GradedAt}");
            }
        }
        catch (RpcException exception) when (exception.StatusCode == StatusCode.Cancelled)
        {
            Console.WriteLine("Da huy luong WatchSubmissions.");
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("Da huy luong WatchSubmissions.");
        }
        finally
        {
            Console.CancelKeyPress -= cancelHandler;
        }
    }
}
