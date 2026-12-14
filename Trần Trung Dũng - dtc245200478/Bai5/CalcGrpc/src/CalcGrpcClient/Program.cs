using CalcGrpc;
using Grpc.Core;
using Grpc.Net.Client;

var serverUrl = args.FirstOrDefault() ?? "http://localhost:5200";
using var channel = GrpcChannel.ForAddress(serverUrl);
var client = new Calculator.CalculatorClient(channel);

Console.WriteLine($"Da ket noi den CalcGrpcService tai {serverUrl}.");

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
catch (RpcException exception)
{
    Console.WriteLine($"Divide(10, 0) -> {exception.StatusCode}: {exception.Status.Detail}");
}

try
{
    await client.AddAsync(
        new CalcRequest { A = 1, B = 2 },
        deadline: DateTime.UtcNow.AddMilliseconds(-1));
}
catch (RpcException exception) when (exception.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("Add voi deadline qua khu -> DeadlineExceeded");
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
        Console.WriteLine("Add bi huy -> Cancelled");
    }
}

Console.WriteLine("Server streaming: bang cuu chuong 7");
using (var call = client.MultiplicationTable(new TableRequest { Number = 7, DelayMs = 50 }))
{
    await foreach (var row in call.ResponseStream.ReadAllAsync())
    {
        Console.WriteLine($"nhan dong {row.Step,2}: {row.Line}");
    }
}

Console.WriteLine("Server streaming co deadline 700 ms: bang cuu chuong 9");
using (var call = client.MultiplicationTable(
    new TableRequest { Number = 9, DelayMs = 200 },
    deadline: DateTime.UtcNow.AddMilliseconds(700)))
{
    try
    {
        await foreach (var row in call.ResponseStream.ReadAllAsync())
        {
            Console.WriteLine($"nhan dong {row.Step,2}: {row.Line}");
        }
    }
    catch (RpcException exception) when (exception.StatusCode == StatusCode.DeadlineExceeded)
    {
        Console.WriteLine("Loi RPC: DeadlineExceeded; cac dong da nhan van dung duoc.");
    }
}
