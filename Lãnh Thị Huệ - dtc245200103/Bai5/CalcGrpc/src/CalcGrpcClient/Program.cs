using CalcGrpc;
using Grpc.Core;
using Grpc.Net.Client;

var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5200";
using var channel = GrpcChannel.ForAddress(serverUrl);
var client = new Calculator.CalculatorClient(channel);

Console.WriteLine($"Server: {serverUrl}");
var add = await client.AddAsync(new CalcRequest { A = 10, B = 20 });
Console.WriteLine($"Add(10, 20) = {add.Result}");
var subtract = await client.SubtractAsync(new CalcRequest { A = 10, B = 3 });
Console.WriteLine($"Subtract(10, 3) = {subtract.Result}");
var multiply = await client.MultiplyAsync(new CalcRequest { A = 7, B = 8 });
Console.WriteLine($"Multiply(7, 8) = {multiply.Result}");
var divide = await client.DivideAsync(new CalcRequest { A = 100, B = 4 });
Console.WriteLine($"Divide(100, 4) = {divide.Result}");

try
{
    await client.DivideAsync(new CalcRequest { A = 10, B = 0 });
}
catch (RpcException ex)
{
    Console.WriteLine($"Divide(10, 0) -> Lỗi RPC: {ex.StatusCode} - {ex.Status.Detail}");
}

var sqrt = await client.SqrtAsync(new SqrtRequest { Value = 16 });
Console.WriteLine($"Sqrt(16) = {sqrt.Result}");

try
{
    await client.SqrtAsync(new SqrtRequest { Value = -4 });
}
catch (RpcException ex)
{
    Console.WriteLine($"Sqrt(-4) -> Lỗi RPC: {ex.StatusCode} - {ex.Status.Detail}");
}

Console.WriteLine("\nThử bảng cửu chương không hợp lệ (số 10)");
try
{
    using var invalidTable = client.MultiplicationTable(
        new TableRequest { Number = 10, DelayMs = 100 },
        deadline: DateTime.UtcNow.AddSeconds(3));

    await foreach (var row in invalidTable.ResponseStream.ReadAllAsync())
    {
        Console.WriteLine(row.Line);
    }
}
catch (RpcException ex)
{
    Console.WriteLine($"MultiplicationTable(10) -> Lỗi RPC: {ex.StatusCode} - {ex.Status.Detail}");
}

try
{
    await client.AddAsync(new CalcRequest { A = 1, B = 2 }, deadline: DateTime.UtcNow.AddMilliseconds(-1));
}
catch (RpcException ex)
{
    Console.WriteLine($"Add với deadline quá khứ -> Lỗi RPC: {ex.StatusCode}");
}

using (var cts = new CancellationTokenSource())
{
    cts.Cancel();
    try
    {
        await client.AddAsync(new CalcRequest { A = 1, B = 2 }, cancellationToken: cts.Token);
    }
    catch (RpcException ex)
    {
        Console.WriteLine($"Add bị hủy -> Lỗi RPC: {ex.StatusCode}");
    }
}

Console.WriteLine("\nServer streaming: bảng cửu chương 7");
await ReadTable(client, number: 7, delayMs: 100, deadline: DateTime.UtcNow.AddSeconds(5));

Console.WriteLine("\nServer streaming với deadline 700 ms (mỗi dòng cách nhau 200 ms)");
await ReadTable(client, number: 9, delayMs: 200, deadline: DateTime.UtcNow.AddMilliseconds(700));

Console.WriteLine("\nCountdown từ 5 với deadline 2,5 giây");
var countdownReceived = 0;
try
{
    using var countdown = client.Countdown(
        new CountdownRequest { From = 5 },
        deadline: DateTime.UtcNow.AddMilliseconds(2500));

    await foreach (var tick in countdown.ResponseStream.ReadAllAsync())
    {
        Console.WriteLine($"Countdown: {tick.Value}");
        countdownReceived++;
    }
}
catch (RpcException ex)
{
    Console.WriteLine($"-> Countdown lỗi sau {countdownReceived} phần tử: {ex.StatusCode}");
}

static async Task ReadTable(
    Calculator.CalculatorClient client,
    int number,
    int delayMs,
    DateTime deadline)
{
    var received = 0;
    try
    {
        using var call = client.MultiplicationTable(
            new TableRequest { Number = number, DelayMs = delayMs },
            deadline: deadline);

        await foreach (var row in call.ResponseStream.ReadAllAsync())
        {
            Console.WriteLine(row.Line);
            received++;
        }
    }
    catch (RpcException ex)
    {
        Console.WriteLine($"-> Lỗi RPC sau {received} dòng: {ex.StatusCode}");
    }
}
