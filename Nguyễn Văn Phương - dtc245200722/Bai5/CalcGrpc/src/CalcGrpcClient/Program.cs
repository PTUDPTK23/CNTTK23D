using CalcGrpc;
using Grpc.Core;
using Grpc.Net.Client;

var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5200";

// 1. Kenh toi may chu
using var channel = GrpcChannel.ForAddress(serverUrl);
// 2. Client SINH tu .proto
var client = new Calculator.CalculatorClient(channel);
Console.WriteLine($"Da ket noi den CalcGrpcService tai {serverUrl}.");

try
{
    // 3. Goi nhu goi ham
    var addReply = await client.AddAsync(new CalcRequest { A = 10, B = 20 });
    Console.WriteLine($"Add(10, 20) = {addReply.Result}");

    var subReply = await client.SubtractAsync(new CalcRequest { A = 10, B = 3 });
    Console.WriteLine($"Subtract(10, 3) = {subReply.Result}");

    var mulReply = await client.MultiplyAsync(new CalcRequest { A = 7, B = 8 });
    Console.WriteLine($"Multiply(7, 8) = {mulReply.Result}");

    var divReply = await client.DivideAsync(new CalcRequest { A = 100, B = 4 });
    Console.WriteLine($"Divide(100, 4) = {divReply.Result}");
}
catch (RpcException ex)
{
    // Vd may chu tat -> Unavailable
    Console.WriteLine($"Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
    return;
}

// Buoc 7 - ba co che chong "treo": ma loi, deadline, huy
// (a) Ma loi tu may chu: chia cho 0 -> InvalidArgument
try
{
    await client.DivideAsync(new CalcRequest { A = 10, B = 0 });
}
catch (RpcException ex)
{
    Console.WriteLine($"Divide(10, 0) -> Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
}

// (b) Deadline da qua -> DeadlineExceeded
try
{
    await client.AddAsync(new CalcRequest { A = 1, B = 2 },
        deadline: DateTime.UtcNow.AddMilliseconds(-1));
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine($"Add voi deadline qua khu -> Loi RPC: {ex.StatusCode}");
}

// (c) Huy truoc khi goi -> Cancelled
using (var cts = new CancellationTokenSource())
{
    cts.Cancel();
    try
    {
        await client.AddAsync(new CalcRequest { A = 3, B = 4 }, cancellationToken: cts.Token);
    }
    catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled)
    {
        Console.WriteLine($"Add bi huy -> Loi RPC: {ex.StatusCode}");
    }
}
