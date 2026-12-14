using CalcGrpc;
using Grpc.Core;
using Grpc.Net.Client;

var address = args.Length > 0 ? args[0] : "http://localhost:5200";
using var channel = GrpcChannel.ForAddress(address);
var client = new Calculator.CalculatorClient(channel);
var request = new CalcRequest { A = 10, B = 20 };

Console.WriteLine($"Da ket noi den CalcGrpcService tai {address}.");
Console.WriteLine($"Add({request.A}, {request.B}) = {(await client.AddAsync(request)).Result}");
Console.WriteLine($"Subtract({request.A}, {request.B}) = {(await client.SubtractAsync(request)).Result}");
Console.WriteLine($"Multiply({request.A}, {request.B}) = {(await client.MultiplyAsync(request)).Result}");
Console.WriteLine($"Divide({request.A}, {request.B}) = {(await client.DivideAsync(request)).Result}");
Console.WriteLine($"Sqrt(16) = {(await client.SqrtAsync(new SqrtRequest { Value = 16 })).Result}");

try
{
    await client.DivideAsync(new CalcRequest { A = 10, B = 0 });
}
catch (RpcException exception) when (exception.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Divide by zero: {exception.StatusCode} - {exception.Status.Detail}");
}

try
{
    await client.SqrtAsync(new SqrtRequest { Value = -4 });
}
catch (RpcException exception) when (exception.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Sqrt(-4): {exception.StatusCode} - {exception.Status.Detail}");
}

try
{
    await client.AddAsync(
        new CalcRequest { A = 1, B = 2 },
        deadline: DateTime.UtcNow.AddMilliseconds(-1));
}
catch (RpcException exception) when (exception.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine($"Expired deadline: {exception.StatusCode}");
}

using (var cancellation = new CancellationTokenSource())
{
    cancellation.Cancel();
    try
    {
        await client.AddAsync(
            new CalcRequest { A = 3, B = 4 },
            cancellationToken: cancellation.Token);
    }
    catch (RpcException exception) when (exception.StatusCode == StatusCode.Cancelled)
    {
        Console.WriteLine($"Cancelled request: {exception.StatusCode}");
    }
}

Console.WriteLine("Server-streaming multiplication table:");
using var tableCall = client.MultiplicationTable(
    new TableRequest { Number = 7, DelayMs = 200 },
    deadline: DateTime.UtcNow.AddSeconds(5));
await foreach (var row in tableCall.ResponseStream.ReadAllAsync())
{
    Console.WriteLine($"nhan dong {row.Step}: {row.Line}");
}

using (var invalidTableCall = client.MultiplicationTable(
    new TableRequest { Number = 10, DelayMs = 0 }))
{
    try
    {
        await invalidTableCall.ResponseStream.MoveNext();
    }
    catch (RpcException exception) when (exception.StatusCode == StatusCode.InvalidArgument)
    {
        Console.WriteLine($"MultiplicationTable(10): {exception.StatusCode}");
    }
}

Console.WriteLine("Countdown(5), deadline 2.5 seconds:");
using var countdownCall = client.Countdown(
    new CountdownRequest { From = 5, DelayMs = 1000 },
    deadline: DateTime.UtcNow.AddMilliseconds(2500));
try
{
    await foreach (var tick in countdownCall.ResponseStream.ReadAllAsync())
    {
        Console.WriteLine($"Countdown tick: {tick.Value}");
    }
}
catch (RpcException exception) when (exception.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine($"Countdown stopped: {exception.StatusCode}");
}
