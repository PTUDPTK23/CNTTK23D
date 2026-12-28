using System.Text;
using Grpc.Core;
using Grpc.Net.Client;
using Kitchen.Contracts;

Console.OutputEncoding = Encoding.UTF8;

if (args.Length != 2 || !int.TryParse(args[1], out var mealCount))
{
    Console.Error.WriteLine("Cách dùng: dotnet run --project Client -- \"<tên đoàn>\" <số suất ăn>");
    return 1;
}

using var channel = GrpcChannel.ForAddress("http://localhost:5055");
var client = new MealOrdering.MealOrderingClient(channel);

try
{
    var reply = await client.OrderMealsAsync(
        new OrderMealsRequest { GroupName = args[0], MealCount = mealCount },
        deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"Mã phiếu: {reply.TicketId}");
    return 0;
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.Error.WriteLine("Hết hạn: máy chủ không phản hồi trong 3 giây.");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.Error.WriteLine($"Dữ liệu không hợp lệ: {ex.Status.Detail}");
}
catch (RpcException ex)
{
    Console.Error.WriteLine($"Lỗi gRPC {ex.StatusCode}: {ex.Status.Detail}");
}
return 1;
