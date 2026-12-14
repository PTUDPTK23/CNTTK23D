using CalcGrpc;
using Grpc.Core;
using Grpc.Net.Client;

var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5200";

// 1. Kenh toi may chu   2. Client SINH tu .proto
using var channel = GrpcChannel.ForAddress(serverUrl);
var client = new Calculator.CalculatorClient(channel);

try
{
    // ===== Unary: goi nhu goi ham =====
    var addReply = await client.AddAsync(new CalcRequest { A = 10, B = 20 });
    Console.WriteLine($"Da ket noi den CalcGrpcService tai {serverUrl}.");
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
    // Vi du: may chu dang tat -> Unavailable
    Console.WriteLine($"Khong goi duoc {serverUrl} -> Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
    return 1;
}

// ===== Ma loi: may chu nem InvalidArgument =====
try
{
    await client.DivideAsync(new CalcRequest { A = 10, B = 0 });
}
catch (RpcException ex)
{
    Console.WriteLine($"Divide(10, 0) -> Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
}

// ===== Deadline: han chot da qua =====
try
{
    await client.AddAsync(new CalcRequest { A = 1, B = 2 },
        deadline: DateTime.UtcNow.AddMilliseconds(-1));
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine($"Add voi deadline qua khu -> Loi RPC: {ex.StatusCode}");
}

// ===== Huy: ben goi khong can ket qua nua =====
using var cts = new CancellationTokenSource();
cts.Cancel();
try
{
    await client.AddAsync(new CalcRequest { A = 3, B = 4 },
        cancellationToken: cts.Token);
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled)
{
    Console.WriteLine($"Add bi huy -> Loi RPC: {ex.StatusCode}");
}

// ===== Server streaming: 1 yeu cau, nhan 10 dong =====
Console.WriteLine();
Console.WriteLine("Server streaming: bang cuu chuong 7");
await ReadTableAsync(number: 7, delayMs: 200);

Console.WriteLine();
Console.WriteLine("Luong co deadline 700 ms, moi dong 200 ms");
await ReadTableAsync(number: 9, delayMs: 200, deadline: DateTime.UtcNow.AddMilliseconds(700));

Console.WriteLine();
Console.WriteLine("Bang cuu chuong 10 (ngoai khoang 1-9)");
await ReadTableAsync(number: 10, delayMs: 0);

return 0;

async Task ReadTableAsync(int number, int delayMs, DateTime? deadline = null)
{
    var received = 0;
    try
    {
        using var call = client.MultiplicationTable(
            new TableRequest { Number = number, DelayMs = delayMs },
            deadline: deadline);

        await foreach (var row in call.ResponseStream.ReadAllAsync())
        {
            received++;
            Console.WriteLine($"  nhan dong {row.Step}: {row.Line}");
        }
    }
    catch (RpcException ex)
    {
        // Loi co the den GIUA luong: cac dong da nhan van dung duoc.
        var detail = string.IsNullOrEmpty(ex.Status.Detail) ? "" : $" - {ex.Status.Detail}";
        Console.WriteLine($"  -> Loi RPC: {ex.StatusCode} sau {received} dong{detail}");
    }
}
