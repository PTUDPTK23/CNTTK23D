using Grpc.Core;
using Grpc.Net.Client;
using Test02.Grpc;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;

if (args.Length != 2 || !int.TryParse(args[1], out int mealCount))
{
    Console.Error.WriteLine("Cách dùng: Client \"Tên đoàn\" <số suất ăn>");
    return 1;
}

using var channel = GrpcChannel.ForAddress("http://localhost:5200");
var client = new MealOrdering.MealOrderingClient(channel);
var request = new OrderMealsRequest { GroupName = args[0], MealCount = mealCount };

try
{
    var reply = await client.OrderMealsAsync(request, deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"Mã phiếu: {reply.TicketId}");
    return 0;
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.Error.WriteLine("DeadlineExceeded: Hết thời hạn 3 giây chờ phản hồi.");
    return 2;
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.Error.WriteLine($"InvalidArgument: Dữ liệu không hợp lệ. {ex.Status.Detail}");
    return 2;
}
catch (RpcException ex)
{
    Console.Error.WriteLine($"Lỗi gRPC: {ex.StatusCode} - {ex.Status.Detail}");
    return 2;
}
