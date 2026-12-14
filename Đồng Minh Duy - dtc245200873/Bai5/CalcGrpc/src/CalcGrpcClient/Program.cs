using CalcGrpc;
using Grpc.Core;
using Grpc.Net.Client;

var address = args.FirstOrDefault() ?? "http://localhost:5200";
using var channel = GrpcChannel.ForAddress(address);
var calculator = new Calculator.CalculatorClient(channel);
DateTime Deadline() => DateTime.UtcNow.AddSeconds(3);

try
{
    await ShowAsync("Add(10, 20)", calculator.AddAsync(new() { A = 10, B = 20 }, deadline: Deadline()));
    await ShowAsync("Subtract(10, 3)", calculator.SubtractAsync(new() { A = 10, B = 3 }, deadline: Deadline()));
    await ShowAsync("Multiply(7, 8)", calculator.MultiplyAsync(new() { A = 7, B = 8 }, deadline: Deadline()));
    await ShowAsync("Divide(100, 4)", calculator.DivideAsync(new() { A = 100, B = 4 }, deadline: Deadline()));
    await ShowAsync("Sqrt(16)", calculator.SqrtAsync(new() { Value = 16 }, deadline: Deadline()));
    await ExpectErrorAsync("Sqrt(-4)", StatusCode.InvalidArgument, async () =>
        await ShowAsync("Sqrt(-4)", calculator.SqrtAsync(new() { Value = -4 }, deadline: Deadline())));
    await ExpectErrorAsync("Divide(10, 0)", StatusCode.InvalidArgument, async () =>
        await ShowAsync("Divide(10, 0)", calculator.DivideAsync(new() { A = 10 }, deadline: Deadline())));
    await ExpectErrorAsync("Deadline qua khu", StatusCode.DeadlineExceeded, async () =>
        await ShowAsync("Add", calculator.AddAsync(new() { A = 1 }, deadline: DateTime.UtcNow.AddSeconds(-1))));
    await ExpectErrorAsync("Huy Add", StatusCode.Cancelled, async () =>
        await ShowAsync("Add", calculator.AddAsync(new() { A = 1 }, cancellationToken: new CancellationToken(true))));

    var count = await PrintTableAsync(7, 100, Deadline());
    if (count != 10)
        throw new InvalidOperationException($"Bang nhan co {count} dong thay vi 10.");
    await ExpectErrorAsync("Bang 10", StatusCode.InvalidArgument, async () =>
        await PrintTableAsync(10, 0, Deadline()));
    await ExpectErrorAsync("Bang 9 voi deadline 700 ms", StatusCode.DeadlineExceeded, async () =>
        await PrintTableAsync(9, 200, DateTime.UtcNow.AddMilliseconds(700)));

    var ticks = 0;
    await ExpectErrorAsync("Countdown(5), deadline 2,5 s", StatusCode.DeadlineExceeded, async () =>
    {
        using var call = calculator.Countdown(new() { Number = 5 }, deadline: DateTime.UtcNow.AddMilliseconds(2500));
        await foreach (var tick in call.ResponseStream.ReadAllAsync())
        {
            Console.WriteLine($"Countdown: {tick.Value}");
            ticks++;
        }
    });
    Console.WriteLine($"Countdown nhan {ticks} phan tu.");
    return 0;
}
catch (RpcException error)
{
    Console.Error.WriteLine($"Loi RPC: {error.StatusCode} - {error.Status.Detail}");
    return 1;
}
catch (InvalidOperationException error)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}

async Task<int> PrintTableAsync(int number, int delay, DateTime deadline)
{
    Console.WriteLine($"Bang nhan {number}:");
    using var call = calculator.MultiplicationTable(new() { Number = number, DelayMs = delay }, deadline: deadline);
    var count = 0;
    await foreach (var row in call.ResponseStream.ReadAllAsync())
    {
        Console.WriteLine($"Nhan dong {row.Step}: {row.Line}");
        count++;
    }

    return count;
}

static async Task ShowAsync(string label, AsyncUnaryCall<CalcReply> call)
{
    using (call)
    {
        var response = await call.ResponseAsync;
        Console.WriteLine($"{label} = {response.Result}");
    }
}

static async Task ExpectErrorAsync(string label, StatusCode expected, Func<Task> action)
{
    try
    {
        await action();
    }
    catch (RpcException error) when (error.StatusCode == expected)
    {
        Console.WriteLine($"{label} -> {error.StatusCode}: {error.Status.Detail}");
        return;
    }

    throw new InvalidOperationException($"{label}: dang cho {expected}.");
}
