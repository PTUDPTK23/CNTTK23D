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

// Buoc 8 - server streaming: mot yeu cau, doc nhieu dong bang await foreach
Console.WriteLine();
Console.WriteLine("Server streaming: bang cuu chuong 7");
using (var call = client.MultiplicationTable(new TableRequest { Number = 7, DelayMs = 200 }))
{
    await foreach (var row in call.ResponseStream.ReadAllAsync())
    {
        Console.WriteLine($"nhan dong {row.Step,2}: {row.Line}");
    }
}

// Luong co deadline 700 ms, moi dong 200 ms -> bi cat giua chung
Console.WriteLine();
Console.WriteLine("Luong co deadline 700 ms, moi dong 200 ms");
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
catch (RpcException ex)
{
    Console.WriteLine($"-> Loi RPC: {ex.StatusCode} sau {received} dong");
}

// May chu kiem tra du lieu: Number ngoai 1..9 -> InvalidArgument
try
{
    using var call = client.MultiplicationTable(new TableRequest { Number = 10, DelayMs = 0 });
    await foreach (var row in call.ResponseStream.ReadAllAsync())
    {
        Console.WriteLine(row.Line);
    }
}
catch (RpcException ex)
{
    Console.WriteLine($"MultiplicationTable(10) -> Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
}
