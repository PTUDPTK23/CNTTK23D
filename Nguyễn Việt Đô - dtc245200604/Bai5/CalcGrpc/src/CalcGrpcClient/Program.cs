using CalcGrpc;
using Grpc.Core;
using Grpc.Net.Client;

using var channel = GrpcChannel.ForAddress(args.Length > 0 ? args[0] : "http://localhost:5200");
var client = new Calculator.CalculatorClient(channel);
DateTime Deadline() => DateTime.UtcNow.AddSeconds(3);

try
{
    var add = await client.AddAsync(new CalcRequest { A = 10, B = 20 }, deadline: Deadline());
    var subtract = await client.SubtractAsync(new CalcRequest { A = 10, B = 3 }, deadline: Deadline());
    var multiply = await client.MultiplyAsync(new CalcRequest { A = 7, B = 8 }, deadline: Deadline());
    var divide = await client.DivideAsync(new CalcRequest { A = 100, B = 4 }, deadline: Deadline());

    Console.WriteLine($"Add(10, 20) = {add.Result}");
    Console.WriteLine($"Subtract(10, 3) = {subtract.Result}");
    Console.WriteLine($"Multiply(7, 8) = {multiply.Result}");
    Console.WriteLine($"Divide(100, 4) = {divide.Result}");

    await ShowError("Divide(10, 0)", async () => await client.DivideAsync(new CalcRequest { A = 10, B = 0 }, deadline: Deadline()));
    await ShowError("Add voi deadline qua khu", async () => await client.AddAsync(new CalcRequest { A = 1, B = 2 }, deadline: DateTime.UtcNow.AddMilliseconds(-1)));
    using var cts = new CancellationTokenSource();
    cts.Cancel();
    await ShowError("Add bi huy", async () => await client.AddAsync(new CalcRequest { A = 3, B = 4 }, cancellationToken: cts.Token));

    Console.WriteLine("Server streaming: bang cuu chuong 7");
    await ShowTable(7, Deadline());
    Console.WriteLine("Server streaming: bang 9 voi deadline 700 ms");
    await ShowTable(9, DateTime.UtcNow.AddMilliseconds(700));
    return 0;
}
catch (RpcException ex)
{
    Console.WriteLine($"Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
    return 1;
}

async Task ShowTable(int number, DateTime deadline)
{
    using var call = client.MultiplicationTable(new TableRequest { Number = number, DelayMs = 200 }, deadline: deadline);
    var count = 0;
    try
    {
        await foreach (var row in call.ResponseStream.ReadAllAsync())
        {
            count++;
            Console.WriteLine($"nhan dong {row.Step}: {row.Line}");
        }
    }
    catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded && number == 9)
    {
        Console.WriteLine($"Loi RPC: {ex.StatusCode} sau {count} dong");
    }
}

static async Task ShowError(string label, Func<Task> action)
{
    try { await action(); }
    catch (RpcException ex) { Console.WriteLine($"{label} -> Loi RPC: {ex.StatusCode} - {ex.Status.Detail}"); }
}
