using Grpc.Core;
using Grpc.Net.Client;
using Test02.Contracts;

if (args.Length < 2 || !int.TryParse(args[1], out var meals))
{
    Console.WriteLine("Cách dùng: Client <tên-đội> <số-suất>");
    return;
}

using var channel = GrpcChannel.ForAddress(Environment.GetEnvironmentVariable("GRPC_SERVER") ?? "http://localhost:5000");
var client = new OrderService.OrderServiceClient(channel);
try
{
    var reply = await client.OrderMealsAsync(
        new OrderMealsRequest { TeamName = args[0], Meals = meals },
        deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine(reply.Message);
}
catch (RpcException ex)
{
    var message = ex.StatusCode switch
    {
        StatusCode.DeadlineExceeded => "Hết thời gian chờ server (deadline 3 giây).",
        StatusCode.InvalidArgument => $"Dữ liệu không hợp lệ: {ex.Status.Detail}",
        _ => $"gRPC {ex.StatusCode}: {ex.Status.Detail}"
    };
    Console.Error.WriteLine(message);
    Environment.ExitCode = 1;
}
