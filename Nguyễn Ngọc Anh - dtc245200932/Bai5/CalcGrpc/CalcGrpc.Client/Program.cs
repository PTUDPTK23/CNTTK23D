using CalcGrpc.Server;
using Grpc.Core;
using Grpc.Net.Client;

using var channel = GrpcChannel.ForAddress("http://localhost:5200");
var client = new Calculator.CalculatorClient(channel);
var request = new BinaryOperationRequest { Left = 18, Right = 6 };
var deadline = DateTime.UtcNow.AddSeconds(5);

try
{
    Console.WriteLine($"18 + 6 = {(await client.AddAsync(request, deadline: deadline)).Result}");
    Console.WriteLine($"18 - 6 = {(await client.SubtractAsync(request, deadline: deadline)).Result}");
    Console.WriteLine($"18 * 6 = {(await client.MultiplyAsync(request, deadline: deadline)).Result}");
    Console.WriteLine($"18 / 6 = {(await client.DivideAsync(request, deadline: deadline)).Result}");

    try
    {
        await client.DivideAsync(new BinaryOperationRequest { Left = 18, Right = 0 }, deadline: deadline);
    }
    catch (RpcException exception) when (exception.StatusCode == StatusCode.InvalidArgument)
    {
        Console.WriteLine($"Divide by zero rejected: {exception.Status.Detail}");
    }

    using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(5));
    using var table = client.MultiplicationTable(
        new MultiplicationTableRequest { Number = 7 },
        deadline: deadline,
        cancellationToken: cancellation.Token);

    await foreach (var row in table.ResponseStream.ReadAllAsync(cancellation.Token))
    {
        Console.WriteLine($"7 x {row.Multiplier} = {row.Result}");
    }
}
catch (RpcException exception)
{
    Console.Error.WriteLine($"gRPC call failed ({exception.StatusCode}): {exception.Status.Detail}");
    Environment.ExitCode = 1;
}
