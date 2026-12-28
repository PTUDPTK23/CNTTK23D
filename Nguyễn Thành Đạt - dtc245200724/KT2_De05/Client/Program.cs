using Grpc.Core;
using Grpc.Net.Client;
using MealOrders;

if (args.Length < 2 || !int.TryParse(args[^1], out var mealCount))
{
    Console.Error.WriteLine("Cách dùng: Client <tên đoàn> <số suất ăn>");
    return 1;
}
var groupName = string.Join(' ', args[..^1]);

using var channel = GrpcChannel.ForAddress("http://localhost:5000");
var client = new MealOrderService.MealOrderServiceClient(channel);
try
{
    var reply = await client.OrderMealsAsync(
        new OrderMealsRequest { GroupName = groupName, MealCount = mealCount },
        deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"Mã phiếu: {reply.TicketId}");
    return 0;
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.Error.WriteLine("Yêu cầu hết thời gian chờ (3 giây).");
    return 1;
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.Error.WriteLine($"Dữ liệu không hợp lệ: {ex.Status.Detail}");
    return 1;
}
catch (RpcException ex)
{
    Console.Error.WriteLine($"Lỗi gRPC ({ex.StatusCode}): {ex.Status.Detail}");
    return 1;
}
