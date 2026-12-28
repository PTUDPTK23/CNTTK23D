using System.Text;
using Grpc.Core;
using Grpc.Net.Client;
using KitchenOrders.Grpc;

Console.OutputEncoding = Encoding.UTF8;

if (args.Length < 2)
{
    Console.Error.WriteLine("Cách dùng: Client <ten-doan> <so-suat> [dia-chi-server]");
    Console.Error.WriteLine("Ví dụ:     dotnet run --project Client -- \"Doan KTX A\" 25");
    return 1;
}

var groupName = args[0];

if (!int.TryParse(args[1], out var mealCount))
{
    Console.Error.WriteLine($"Số suất ăn không phải số nguyên hợp lệ: '{args[1]}'.");
    return 1;
}

var serverAddress = args.Length >= 3 ? args[2] : "http://localhost:5000";

using var channel = GrpcChannel.ForAddress(serverAddress);
var client = new MealOrderService.MealOrderServiceClient(channel);

var request = new OrderMealsRequest
{
    GroupName = groupName,
    MealCount = mealCount
};

try
{
    var reply = await client.OrderMealsAsync(
        request,
        deadline: DateTime.UtcNow.AddSeconds(3));

    Console.WriteLine($"Mã phiếu: {reply.TicketId}");
    return 0;
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.Error.WriteLine($"Lỗi hết hạn (DeadlineExceeded): Lời gọi vượt quá 3 giây. Chi tiết: {ex.Status.Detail}");
    return 2;
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.Error.WriteLine($"Lỗi dữ liệu không hợp lệ (InvalidArgument): {ex.Status.Detail}");
    return 3;
}
catch (RpcException ex)
{
    Console.Error.WriteLine($"Lỗi gRPC ({ex.StatusCode}): {ex.Status.Detail}");
    return 4;
}
