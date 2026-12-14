using System.Diagnostics;
using System.Net.Sockets;
using System.Text.Json;
using EduSubmit.Grpc;
using Grpc.Net.Client;

namespace Submission.GrpcClient;

public static class BenchmarkRunner
{
    private const int Iterations = 100;
    private const string Answer =
        "gRPC dung hop dong .proto de tao client stub va server stub.";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static async Task RunAsync(string restUrl, string grpcUrl)
    {
        var restBytes = new SocketByteCounter();
        var grpcBytes = new SocketByteCounter();
        using var restHandler = CreateHandler(restBytes);
        using var restClient = new HttpClient(restHandler)
        {
            BaseAddress = new Uri($"{restUrl.TrimEnd('/')}/")
        };

        var grpcHandler = CreateHandler(grpcBytes);
        using var grpcChannel = GrpcChannel.ForAddress(grpcUrl, new GrpcChannelOptions
        {
            HttpHandler = grpcHandler,
            DisposeHttpClient = true
        });
        var grpcClient = new GradingService.GradingServiceClient(grpcChannel);

        var request = new BenchmarkRequest(1, "BENCH", Answer, 1001);
        var jsonBody = JsonSerializer.SerializeToUtf8Bytes(request, JsonOptions);
        var grpcRequest = new GradeSubmissionRequest
        {
            SubmissionId = request.SubmissionId,
            AssignmentId = request.AssignmentId,
            StudentId = request.StudentId,
            AnswerText = request.AnswerText
        };
        var sampleReply = new BenchmarkReply(
            1001,
            8,
            "Bai nop co cau tra loi ro rang, du thong tin chinh.",
            "Grading.GrpcService");
        var jsonReplyBytes = JsonSerializer.SerializeToUtf8Bytes(sampleReply, JsonOptions);
        var grpcReply = new GradeSubmissionReply
        {
            SubmissionId = sampleReply.SubmissionId,
            Score = sampleReply.Score,
            Feedback = sampleReply.Feedback,
            Grader = sampleReply.Grader
        };

        Console.WriteLine("So sanh 100 lan cham cung mot cau tra loi");
        Console.WriteLine($"Noi dung request: JSON {jsonBody.Length} byte | Protobuf {grpcRequest.CalculateSize()} byte");
        Console.WriteLine($"Noi dung response: JSON {jsonReplyBytes.Length} byte | Protobuf {grpcReply.CalculateSize()} byte");
        Console.WriteLine("Do byte tren socket TCP (gom header, khung, request va response; HTTP khong TLS).");

        // Warm each persistent connection once; exclude connection setup from the 100-call sample.
        await SendRestAsync(restClient, jsonBody);
        await grpcClient.GradeSubmissionAsync(grpcRequest);
        restBytes.Reset();
        grpcBytes.Reset();

        var restWatch = Stopwatch.StartNew();
        for (var i = 0; i < Iterations; i++)
        {
            await SendRestAsync(restClient, jsonBody);
        }

        restWatch.Stop();

        var grpcWatch = Stopwatch.StartNew();
        for (var i = 0; i < Iterations; i++)
        {
            await grpcClient.GradeSubmissionAsync(grpcRequest);
        }

        grpcWatch.Stop();

        var restSnapshot = restBytes.Snapshot();
        var grpcSnapshot = grpcBytes.Snapshot();
        var restTotal = restSnapshot.Sent + restSnapshot.Received;
        var grpcTotal = grpcSnapshot.Sent + grpcSnapshot.Received;
        var ratio = restTotal == 0 ? 0 : grpcTotal * 100d / restTotal;

        Console.WriteLine($"REST : {restSnapshot.Sent,7} gui, {restSnapshot.Received,7} nhan, {restTotal,7} byte, {restWatch.Elapsed.TotalMilliseconds,7:F1} ms");
        Console.WriteLine($"gRPC : {grpcSnapshot.Sent,7} gui, {grpcSnapshot.Received,7} nhan, {grpcTotal,7} byte, {grpcWatch.Elapsed.TotalMilliseconds,7:F1} ms");
        Console.WriteLine($"gRPC / REST (tong byte): {ratio:F1}%");
        Console.WriteLine("Thoi gian phu thuoc may va tai; chay lai de so sanh.");
    }

    private static SocketsHttpHandler CreateHandler(SocketByteCounter counter) => new()
    {
        ConnectCallback = async (context, cancellationToken) =>
        {
            var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
            try
            {
                await socket.ConnectAsync(context.DnsEndPoint, cancellationToken);
                return new CountingNetworkStream(
                    new NetworkStream(socket, ownsSocket: true),
                    counter);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }
    };

    private static async Task SendRestAsync(HttpClient client, byte[] body)
    {
        using var content = new ByteArrayContent(body);
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
        using var response = await client.PostAsync("api/grading", content);
        response.EnsureSuccessStatusCode();
        await response.Content.ReadAsByteArrayAsync();
    }

    private sealed record BenchmarkRequest(
        int AssignmentId,
        string StudentId,
        string AnswerText,
        int SubmissionId);

    private sealed record BenchmarkReply(int SubmissionId, int Score, string Feedback, string Grader);
}
