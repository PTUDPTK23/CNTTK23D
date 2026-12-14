using CalcGrpc;
using Grpc.Core;
using Grpc.Net.Client;

AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);
var serverUrl = args.FirstOrDefault() ?? "http://localhost:5200";
using var channel = GrpcChannel.ForAddress(serverUrl);
var client = new Calculator.CalculatorClient(channel);
Console.WriteLine($"Da ket noi den CalcGrpcService tai {serverUrl}.");

var add = await client.AddAsync(new CalcRequest { A = 10, B = 20 });
var sub = await client.SubtractAsync(new CalcRequest { A = 10, B = 3 });
var mul = await client.MultiplyAsync(new CalcRequest { A = 7, B = 8 });
var div = await client.DivideAsync(new CalcRequest { A = 100, B = 4 });
Console.WriteLine($"Add(10, 20) = {add.Result}");
Console.WriteLine($"Subtract(10, 3) = {sub.Result}");
Console.WriteLine($"Multiply(7, 8) = {mul.Result}");
Console.WriteLine($"Divide(100, 4) = {div.Result}");

try { await client.DivideAsync(new CalcRequest { A = 10, B = 0 }); }
catch (RpcException ex) { Console.WriteLine($"Divide(10, 0) -> Loi RPC: {ex.StatusCode} - {ex.Status.Detail}"); }
Console.WriteLine($"Sqrt(16) = {(await client.SqrtAsync(new SqrtRequest { Value = 16 })).Result}");
try { await client.SqrtAsync(new SqrtRequest { Value = -4 }); }
catch (RpcException ex) { Console.WriteLine($"Sqrt(-4) -> Loi RPC: {ex.StatusCode} - {ex.Status.Detail}"); }

try
{
    await client.AddAsync(new CalcRequest { A = 1, B = 2 }, deadline: DateTime.UtcNow.AddMilliseconds(-1));
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("Add voi deadline qua khu -> Loi RPC: DeadlineExceeded");
}

using (var cancellation = new CancellationTokenSource())
{
    cancellation.Cancel();
    try { await client.AddAsync(new CalcRequest { A = 3, B = 4 }, cancellationToken: cancellation.Token); }
    catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled)
    { Console.WriteLine("Add bi huy -> Loi RPC: Cancelled"); }
}

Console.WriteLine("Server streaming: bang cuu chuong 7");
using (var table = client.MultiplicationTable(new TableRequest { Number = 7, DelayMs = 100 }))
{
    await foreach (var row in table.ResponseStream.ReadAllAsync())
        Console.WriteLine($"nhan dong {row.Step,2}: {row.Line}");
}

Console.WriteLine("Luồng dem nguoc N=5, deadline 2.5 giay");
var received = 0;
try
{
    using var countdown = client.Countdown(new CountdownRequest { Start = 5, DelayMs = 1000 },
        deadline: DateTime.UtcNow.AddMilliseconds(2500));
    await foreach (var tick in countdown.ResponseStream.ReadAllAsync())
    {
        received++;
        Console.WriteLine($"nhan tick: {tick.Value}");
    }
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine($"-> DeadlineExceeded sau {received} phan tu");
}

Console.WriteLine("Luồng dem nguoc N=5, huy sau 100 ms");
using (var cancellation = new CancellationTokenSource(100))
{
    try
    {
        using var countdown = client.Countdown(new CountdownRequest { Start = 5, DelayMs = 1000 },
            cancellationToken: cancellation.Token);
        await foreach (var tick in countdown.ResponseStream.ReadAllAsync()) Console.WriteLine(tick.Value);
    }
    catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled)
    { Console.WriteLine("-> Cancelled; server streaming da dung"); }
}
