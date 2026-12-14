using EduSubmit.Grpc;
using Grpc.Net.Client;
using Submission.GrpcClient;

var command = args.FirstOrDefault()?.ToLowerInvariant() ?? "grade";
if (command == "benchmark")
{
    var restUrl = args.ElementAtOrDefault(1) ?? "http://localhost:5000";
    var grpcUrl = args.ElementAtOrDefault(2) ?? "http://localhost:5101";
    await BenchmarkRunner.RunAsync(restUrl, grpcUrl);
    return;
}

var gradingUrl = command is "history" or "watch"
    ? args.ElementAtOrDefault(2) ?? "http://localhost:5101"
    : args.ElementAtOrDefault(1) ?? "http://localhost:5101";
using var channel = GrpcChannel.ForAddress(gradingUrl);
var client = new GradingService.GradingServiceClient(channel);
var app = new SubmissionGrpcClient(client);

switch (command)
{
    case "grade":
        await app.GradeAsync();
        break;
    case "history":
        await app.ShowHistoryAsync(args.ElementAtOrDefault(1) ?? "SV001");
        break;
    case "watch":
        await app.WatchAsync(args.ElementAtOrDefault(1) ?? "SV001");
        break;
    default:
        Console.WriteLine("Lenh: grade | history <studentId> [grpcUrl] | watch <studentId> [grpcUrl] | benchmark [restUrl] [grpcUrl]");
        break;
}
