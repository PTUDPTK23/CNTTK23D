using CalcGrpc;
using Grpc.Core;
using Grpc.Net.Client;

var address = args.FirstOrDefault() ?? "http://localhost:5200";
using var channel = GrpcChannel.ForAddress(address);
var calculator = new Calculator.CalculatorClient(channel);
DateTime Limit() => DateTime.UtcNow.AddSeconds(3);

try
{
    Console.WriteLine($"Add(10, 20) = {(await calculator.AddAsync(new() { A = 10, B = 20 }, deadline: Limit())).Result}");
    Console.WriteLine($"Subtract(10, 3) = {(await calculator.SubtractAsync(new() { A = 10, B = 3 }, deadline: Limit())).Result}");
    Console.WriteLine($"Multiply(7, 8) = {(await calculator.MultiplyAsync(new() { A = 7, B = 8 }, deadline: Limit())).Result}");
    Console.WriteLine($"Divide(100, 4) = {(await calculator.DivideAsync(new() { A = 100, B = 4 }, deadline: Limit())).Result}");
    Console.WriteLine($"Sqrt(16) = {(await calculator.SqrtAsync(new() { Value = 16 }, deadline: Limit())).Result}");

    await CheckErrorAsync("Divide(10, 0)", StatusCode.InvalidArgument, async () =>
        await calculator.DivideAsync(new() { A = 10, B = 0 }, deadline: Limit()));
    await CheckErrorAsync("Sqrt(-4)", StatusCode.InvalidArgument, async () =>
        await calculator.SqrtAsync(new() { Value = -4 }, deadline: Limit()));
    await CheckErrorAsync("Deadline da het", StatusCode.DeadlineExceeded, async () =>
        await calculator.AddAsync(new() { A = 1, B = 2 }, deadline: DateTime.UtcNow.AddSeconds(-1)));

    using var cancelled = new CancellationTokenSource();
    cancelled.Cancel();
    await CheckErrorAsync("Huy Add", StatusCode.Cancelled, async () =>
        await calculator.AddAsync(new() { A = 1, B = 2 }, deadline: Limit(), cancellationToken: cancelled.Token));

    var rows = await PrintTableAsync(7, 80, Limit());
    if (rows != 10)
        throw new InvalidOperationException($"Bang nhan 7 thieu dong: {rows}.");

    await CheckErrorAsync("Bang nhan 9 voi deadline 700 ms", StatusCode.DeadlineExceeded, async () =>
        await PrintTableAsync(9, 200, DateTime.UtcNow.AddMilliseconds(700)));

    await CheckErrorAsync("Countdown(5) voi deadline 2.5 s", StatusCode.DeadlineExceeded, async () =>
    {
        using var call = calculator.Countdown(new() { From = 5 }, deadline: DateTime.UtcNow.AddSeconds(2.5));
        await foreach (var tick in call.ResponseStream.ReadAllAsync())
            Console.WriteLine($"Dem nguoc: {tick.Value}");
    });

    return 0;
}
catch (Exception error) when (error is RpcException or InvalidOperationException)
{
    Console.Error.WriteLine(error is RpcException rpc ? $"gRPC {rpc.StatusCode}: {rpc.Status.Detail}" : error.Message);
    return 1;
}

async Task<int> PrintTableAsync(int number, int delayMs, DateTime deadline)
{
    using var call = calculator.MultiplicationTable(new() { Number = number, DelayMs = delayMs }, deadline: deadline);
    var rows = 0;
    await foreach (var row in call.ResponseStream.ReadAllAsync())
    {
        Console.WriteLine($"Dong {row.Step}: {row.Line}");
        rows++;
    }

    return rows;
}

static async Task CheckErrorAsync(string label, StatusCode expected, Func<Task> action)
{
    try
    {
        await action();
    }
    catch (RpcException error) when (error.StatusCode == expected)
    {
        Console.WriteLine($"{label}: {error.StatusCode}");
        return;
    }

    throw new InvalidOperationException($"{label}: khong nhan duoc ma loi {expected}.");
}
