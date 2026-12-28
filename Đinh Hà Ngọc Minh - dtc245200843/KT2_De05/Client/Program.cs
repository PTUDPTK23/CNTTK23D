using Grpc.Core;
using Grpc.Net.Client;
using Kitchen.Contracts;

if (args.Length < 2 || !int.TryParse(args[1], out var mealCount))
{
    Console.WriteLine("Cách dùng: dotnet run --project Client -- \"<Tên đoàn>\" <Số suất ăn>");
    return;
}

var groupName = args[0];

using var channel = GrpcChannel.ForAddress("http://localhost:5000");
var client = new KitchenService.KitchenServiceClient(channel);

try
{
    var deadline = DateTime.UtcNow.AddSeconds(3);
    var reply = await client.OrderMealsAsync(
        new OrderMealsRequest
        {
            GroupName = groupName,
            MealCount = mealCount
        },
        deadline: deadline);

    Console.WriteLine($"Đặt suất ăn thành công! Mã phiếu: {reply.TicketId}");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("Lỗi hết hạn (DeadlineExceeded): Máy chủ phản hồi quá 3 giây.");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Lỗi dữ liệu không hợp lệ (InvalidArgument): {ex.Status.Detail}");
}
catch (RpcException ex)
{
    Console.WriteLine($"Lỗi gRPC ({ex.StatusCode}): {ex.Status.Detail}");
}
