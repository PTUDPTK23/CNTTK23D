using Grpc.Net.Client;
using Meals.Contracts;
using Grpc.Core;

if (args.Length != 2 || !int.TryParse(args[1], out var count))
{
    Console.WriteLine("Cách dùng: dotnet run --project Client -- \"Đoàn A\" 3");
    return;
}

using var channel = GrpcChannel.ForAddress("http://localhost:5100");
var client = new MealService.MealServiceClient(channel);

try
{
    var request = new OrderMealsRequest
    {
        GroupName = args[0],
        MealCount = count
    };

    var reply = await client.OrderMealsAsync(
        request,
        deadline: DateTime.UtcNow.AddSeconds(3));

    Console.WriteLine($"Mã phiếu: {reply.TicketId}");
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
    Console.WriteLine($"Lỗi gRPC: {ex.StatusCode} - {ex.Status.Detail}");
}