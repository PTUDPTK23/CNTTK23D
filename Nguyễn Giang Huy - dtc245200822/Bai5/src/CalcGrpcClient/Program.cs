using CalcGrpc;
using Grpc.Core;
using Grpc.Net.Client;

var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5200";
using var channel = GrpcChannel.ForAddress(serverUrl);
var client = new Calculator.CalculatorClient(channel);

try
{
    Console.WriteLine($"Da ket noi den CalcGrpcService tai {serverUrl}.");
    Console.WriteLine($"Add(10, 20) = {(await client.AddAsync(new CalcRequest { A = 10, B = 20 })).Result}");
    Console.WriteLine($"Subtract(10, 3) = {(await client.SubtractAsync(new CalcRequest { A = 10, B = 3 })).Result}");
    Console.WriteLine($"Multiply(7, 8) = {(await client.MultiplyAsync(new CalcRequest { A = 7, B = 8 })).Result}");
    Console.WriteLine($"Divide(100, 4) = {(await client.DivideAsync(new CalcRequest { A = 100, B = 4 })).Result}");

    try
    {
        await client.DivideAsync(new CalcRequest { A = 10, B = 0 });
    }
    catch (RpcException ex)
    {
        Console.WriteLine($"Divide(10, 0) -> {ex.StatusCode}: {ex.Status.Detail}");
    }

    using (var cancelled = new CancellationTokenSource())
    {
        cancelled.Cancel();
        try
        {
            await client.AddAsync(new CalcRequest { A = 3, B = 4 }, cancellationToken: cancelled.Token);
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled)
        {
            Console.WriteLine("Add bi huy -> Cancelled");
        }
    }

    Console.WriteLine("Server streaming: bang cuu chuong 7");
    using (var call = client.MultiplicationTable(new TableRequest { Number = 7, DelayMs = 100 }))
    {
        await foreach (var row in call.ResponseStream.ReadAllAsync())
            Console.WriteLine($"nhan dong {row.Step,2}: {row.Line}");
    }

    Console.WriteLine("Luồng co deadline 700 ms, moi dong 200 ms:");
    var received = 0;
    try
    {
        using var call = client.MultiplicationTable(
            new TableRequest { Number = 9, DelayMs = 200 },
            deadline: DateTime.UtcNow.AddMilliseconds(700));
        await foreach (var row in call.ResponseStream.ReadAllAsync())
        {
            received++;
            Console.WriteLine($"nhan dong {row.Step,2}: {row.Line}");
        }
    }
    catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
    {
        Console.WriteLine($"Loi RPC: DeadlineExceeded sau {received} dong");
    }
}
catch (RpcException ex)
{
    Console.Error.WriteLine($"Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
    Environment.ExitCode = 1;
}
