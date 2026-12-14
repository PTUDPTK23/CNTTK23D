using Grpc.Core;
using CalcGrpc;
using Grpc.Net.Client;

var serverUrl = args.FirstOrDefault() ?? "http://localhost:5200";
using var channel = GrpcChannel.ForAddress(serverUrl);
var client = new Calculator.CalculatorClient(channel);

var add = await client.AddAsync(new CalcRequest { A = 10, B = 20 });
Console.WriteLine($"Da ket noi den CalcGrpcService tai {serverUrl}.");
Console.WriteLine($"Add(10, 20) = {add.Result}");

var multiply = await client.MultiplyAsync(new CalcRequest { A = 7, B = 8 });
Console.WriteLine($"Multiply(7, 8) = {multiply.Result}");

var divide = await client.DivideAsync(new CalcRequest { A = 100, B = 4 });
Console.WriteLine($"Divide(100, 4) = {divide.Result}");

try
{
    await client.DivideAsync(new CalcRequest { A = 10, B = 0 });
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Divide(10, 0) -> Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
}

try
{
    await client.AddAsync(
        new CalcRequest { A = 1, B = 2 },
        deadline: DateTime.UtcNow.AddMilliseconds(-1));
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine($"Add voi deadline qua khu -> Loi RPC: {ex.StatusCode}");
}

using var cancellation = new CancellationTokenSource();
cancellation.Cancel();

try
{
    await client.AddAsync(
        new CalcRequest { A = 3, B = 4 },
        cancellationToken: cancellation.Token);
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled)
{
    Console.WriteLine($"Add bi huy -> Loi RPC: {ex.StatusCode}");
}

await PrintTableAsync(7);
await PrintTableAsync(9, TimeSpan.FromMilliseconds(700));

async Task PrintTableAsync(int number, TimeSpan? timeLimit = null)
{
    Console.WriteLine();
    Console.WriteLine(timeLimit is null
        ? $"Server streaming: bang cuu chuong {number}"
        : $"Server streaming: bang {number}, deadline {timeLimit.Value.TotalMilliseconds} ms");

    DateTime? deadline = timeLimit is { } limit ? DateTime.UtcNow + limit : null;
    using var call = client.MultiplicationTable(
        new TableRequest { Number = number, DelayMs = 200 },
        deadline: deadline);

    var received = 0;
    try
    {
        await foreach (var row in call.ResponseStream.ReadAllAsync())
        {
            received++;
            Console.WriteLine($"nhan dong {row.Step,2}: {row.Line}");
        }
    }
    catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
    {
        Console.WriteLine($"-> Loi RPC: {ex.StatusCode} sau {received} dong");
    }
}
