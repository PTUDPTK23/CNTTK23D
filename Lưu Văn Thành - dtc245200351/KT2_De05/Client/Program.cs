using Grpc.Core;
using Grpc.Net.Client;
using MealOrdering;

if (args.Length < 2)
{
    Console.Error.WriteLine("Cách dùng: Client <tên đoàn> <số suất ăn>");
    return 1;
}

if (!int.TryParse(args[^1], out var mealCount))
{
    Console.Error.WriteLine("Số suất ăn phải là số nguyên.");
    return 1;
}
var groupName = string.Join(' ', args[..^1]);

using var channel = GrpcChannel.ForAddress("http://localhost:5001");
var client = new MealOrderingService.MealOrderingServiceClient(channel);
try
{
    var reply = await client.OrderMealsAsync(new OrderMealsRequest
    {
        GroupName = groupName,
        MealCount = mealCount
    }, deadline: DateTime.UtcNow.AddSeconds(3));

    Console.WriteLine($"Mã phiếu: {reply.TicketId}");
    return 0;
}
catch (RpcException exception) when (exception.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.Error.WriteLine("Yêu cầu hết thời gian chờ (deadline 3 giây).");
    return 1;
}
catch (RpcException exception) when (exception.StatusCode == StatusCode.InvalidArgument)
{
    Console.Error.WriteLine($"Dữ liệu không hợp lệ: {exception.Status.Detail}");
    return 1;
}
catch (RpcException exception)
{
    Console.Error.WriteLine($"Lỗi gRPC ({exception.StatusCode}): {exception.Status.Detail}");
    return 1;
}
