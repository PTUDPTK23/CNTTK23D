using CalcGrpc;
using Grpc.Core;
using Grpc.Net.Client;

var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5200";

// 1. Kênh tới máy chủ
using var channel = GrpcChannel.ForAddress(serverUrl);
// 2. Client SINH từ .proto
var client = new Calculator.CalculatorClient(channel);
Console.WriteLine($"Da ket noi den CalcGrpcService tai {serverUrl}.");

// 3. Gọi như gọi hàm (unary)
var add = await client.AddAsync(new CalcRequest { A = 10, B = 20 });
Console.WriteLine($"Add(10, 20) = {add.Result}");
var sub = await client.SubtractAsync(new CalcRequest { A = 10, B = 3 });
Console.WriteLine($"Subtract(10, 3) = {sub.Result}");
var mul = await client.MultiplyAsync(new CalcRequest { A = 7, B = 8 });
Console.WriteLine($"Multiply(7, 8) = {mul.Result}");
var div = await client.DivideAsync(new CalcRequest { A = 100, B = 4 });
Console.WriteLine($"Divide(100, 4) = {div.Result}");

// Luyện tập bài A: căn bậc hai
var sqrt = await client.SqrtAsync(new SqrtRequest { Value = 16 });
Console.WriteLine($"Sqrt(16) = {sqrt.Result}");
try { await client.SqrtAsync(new SqrtRequest { Value = -4 }); }
catch (RpcException ex) { Console.WriteLine($"Sqrt(-4) -> Loi RPC: {ex.StatusCode} - {ex.Status.Detail}"); }

// 4. Lỗi: chia cho 0
try { await client.DivideAsync(new CalcRequest { A = 10, B = 0 }); }
catch (RpcException ex) { Console.WriteLine($"Divide(10, 0) -> Loi RPC: {ex.StatusCode} - {ex.Status.Detail}"); }

// 5. Deadline đã qua
try { await client.AddAsync(new CalcRequest { A = 1, B = 2 }, deadline: DateTime.UtcNow.AddMilliseconds(-1)); }
catch (RpcException ex) { Console.WriteLine($"Add voi deadline qua khu -> Loi RPC: {ex.StatusCode}"); }

// 6. Hủy
using (var cts = new CancellationTokenSource())
{
    cts.Cancel();
    try { await client.AddAsync(new CalcRequest { A = 3, B = 4 }, cancellationToken: cts.Token); }
    catch (RpcException ex) { Console.WriteLine($"Add bi huy -> Loi RPC: {ex.StatusCode}"); }
}

// 7. Server streaming: bảng cửu chương 7
Console.WriteLine("\nServer streaming: bang cuu chuong 7");
using (var call = client.MultiplicationTable(new TableRequest { Number = 7, DelayMs = 200 }))
{
    await foreach (var row in call.ResponseStream.ReadAllAsync())
        Console.WriteLine($"  nhan dong {row.Step,2}: {row.Line}");
}

// 8. Luồng có deadline 700 ms, mỗi dòng 200 ms -> bị cắt giữa chừng
Console.WriteLine("\nLuong co deadline 700 ms:");
var count = 0;
try
{
    using var call = client.MultiplicationTable(new TableRequest { Number = 9, DelayMs = 200 },
        deadline: DateTime.UtcNow.AddMilliseconds(700));
    await foreach (var row in call.ResponseStream.ReadAllAsync())
    {
        count++;
        Console.WriteLine($"  nhan dong {row.Step,2}: {row.Line}");
    }
}
catch (RpcException ex) { Console.WriteLine($"  -> Loi RPC: {ex.StatusCode} sau {count} dong"); }
