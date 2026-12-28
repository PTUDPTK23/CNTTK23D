using Grpc.Core;
using Grpc.Net.Client;
using MealOrder.Grpc;

if (args.Length != 2 || !int.TryParse(args[1], out var mealCount))
{
    Console.WriteLine("Cach dung: Client <ten doan> <so suat an>");
    return;
}

using var channel = GrpcChannel.ForAddress("http://localhost:5050");
var client = new MealOrdering.MealOrderingClient(channel);

try
{
    var reply = await client.OrderMealsAsync(
        new OrderMealsRequest { GroupName = args[0], MealCount = mealCount });
    Console.WriteLine($"Ma phieu: {reply.TicketId}");
}
catch (RpcException ex)
{
    Console.WriteLine($"Loi gRPC {ex.StatusCode}: {ex.Status.Detail}");
}
