using CalcGrpc;
using Grpc.Core;
using Grpc.Net.Client;
var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5200";
// 1. Tạo kênh kết nối tới máy chủ
using var channel = GrpcChannel.ForAddress(serverUrl);
// 2. Tạo client từ file .proto
var client = new Calculator.CalculatorClient(channel);
// 3. Gọi các thủ tục Unary
Console.WriteLine($"Da ket noi den CalcGrpcService tai {serverUrl}.");
var addReply = await client.AddAsync(
    new CalcRequest { A = 10, B = 20 });
Console.WriteLine($"Add(10, 20) = {addReply.Result}");
var mulReply = await client.MultiplyAsync(
    new CalcRequest { A = 7, B = 8 });
Console.WriteLine($"Multiply(7, 8) = {mulReply.Result}");
var divideReply = await client.DivideAsync(
    new CalcRequest { A = 100, B = 4 });
Console.WriteLine($"Divide(100, 4) = {divideReply.Result}");
// 4. Kiểm tra mã lỗi khi chia cho 0
try
{
    await client.DivideAsync(
        new CalcRequest { A = 10, B = 0 });
}
catch (RpcException ex)
{
    Console.WriteLine(
        $"Divide(10, 0) -> Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
}
// 5. Kiểm tra Deadline
try
{
    await client.AddAsync(
        new CalcRequest { A = 1, B = 2 },
        deadline: DateTime.UtcNow.AddMilliseconds(-1));
}
catch (RpcException ex)
    when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("Add voi deadline qua khu -> Loi RPC: DeadlineExceeded");
}
// 6. Kiểm tra Cancellation
using var cts = new CancellationTokenSource();
cts.Cancel();
try
{
    await client.AddAsync(
        new CalcRequest { A = 3, B = 4 },
        cancellationToken: cts.Token);
}
catch (RpcException ex)
    when (ex.StatusCode == StatusCode.Cancelled)
{
    Console.WriteLine("Add bi huy -> Loi RPC: Cancelled");
}
// 7. Server Streaming: nhận bảng cửu chương 7
Console.WriteLine("Server streaming: bang cuu chuong 7");

using (var call = client.MultiplicationTable(
    new TableRequest
    {
        Number = 7,
        DelayMs = 200
    }))
{
    await foreach (var row in call.ResponseStream.ReadAllAsync())
    {
        Console.WriteLine(
            $"Nhan dong {row.Step}: {row.Line}");
    }
}
// 8. Server Streaming với Deadline 700 ms
Console.WriteLine("Server streaming: bang cuu chuong 9 - Deadline 700 ms");
try
{
    using var call = client.MultiplicationTable(
        new TableRequest
        {
            Number = 9,
            DelayMs = 200
        },
        deadline: DateTime.UtcNow.AddMilliseconds(700));

    await foreach (var row in call.ResponseStream.ReadAllAsync())
    {
        Console.WriteLine(
            $"Nhan dong {row.Step}: {row.Line}");
    }
}
catch (RpcException ex)
    when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine(
        "Loi RPC: DeadlineExceeded sau cac dong da nhan.");
}
