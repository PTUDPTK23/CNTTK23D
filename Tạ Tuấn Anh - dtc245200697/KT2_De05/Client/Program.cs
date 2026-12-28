using Grpc.Core;
using Grpc.Net.Client;
using Meals;

Console.OutputEncoding = new System.Text.UTF8Encoding(false);

if (args.Length != 2 || !int.TryParse(args[1], out var count))
{
    Console.WriteLine("Cách dùng: Client <tên đoàn> <số suất>");
    return;
}

using var channel = GrpcChannel.ForAddress("http://localhost:5080");
var client = new MealOrdering.MealOrderingClient(channel);
try
{
    var reply = await client.OrderMealsAsync(
        new OrderMealsRequest { GroupName = args[0], MealCount = count },
        deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"Mã phiếu: {reply.TicketCode}");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("Hết thời gian chờ 3 giây.");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Dữ liệu không hợp lệ: {ex.Status.Detail}");
}
catch (RpcException ex)
{
    Console.WriteLine($"Lỗi gRPC {ex.StatusCode}: {ex.Status.Detail}");
}
