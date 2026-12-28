using Grpc.Core;
using Grpc.Net.Client;
using Test02.Meals;

if (args.Length < 2 || !int.TryParse(args[1], out var mealCount))
{
    Console.WriteLine("Cach dung: dotnet run --project .\\Client -- <ten-doan> <so-suat>");
    return;
}

using var channel = GrpcChannel.ForAddress("http://localhost:5107");
var client = new MealOrdering.MealOrderingClient(channel);

try
{
    var reply = await client.OrderMealsAsync(
        new OrderMealsRequest { GroupName = args[0], MealCount = mealCount },
        deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"Ma phieu: {reply.TicketId}");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("Loi: yeu cau het thoi gian cho (deadline 3 giay).");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Loi du lieu InvalidArgument: {ex.Status.Detail}");
}
catch (RpcException ex)
{
    Console.WriteLine($"Loi gRPC {ex.StatusCode}: {ex.Status.Detail}");
}
