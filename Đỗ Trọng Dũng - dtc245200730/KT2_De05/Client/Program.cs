using Grpc.Core;
using Grpc.Net.Client;
using Meals;

if (args.Length != 2 || !int.TryParse(args[1], out var quantity))
{
    Console.WriteLine("Cach dung: dotnet run --project Client -- \"<ten doan>\" <so suat>");
    return;
}

using var channel = GrpcChannel.ForAddress("http://localhost:5001");
var client = new MealService.MealServiceClient(channel);

try
{
    var reply = await client.OrderMealsAsync(
        new OrderMealsRequest { GroupName = args[0], Quantity = quantity },
        deadline: DateTime.UtcNow.AddSeconds(3));

    Console.WriteLine($"dat thanh cong, ma phieu: {reply.TicketId}");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("loi het han: may chu khong tra loi");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"loi du lieu: {ex.Status.Detail}");
}
catch (RpcException ex)
{
    Console.WriteLine($"loi grpc {ex.StatusCode}: {ex.Status.Detail}");
}
