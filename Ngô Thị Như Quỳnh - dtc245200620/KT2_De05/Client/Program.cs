using Grpc.Core;
using Grpc.Net.Client;
using Kitchen.Grpc;

Console.OutputEncoding = System.Text.Encoding.UTF8;

if (args.Length != 2 || !int.TryParse(args[1], out var mealCount))
{
    Console.Error.WriteLine("Cách dùng: dotnet run --project Client -- \"Tên đoàn\" <số suất ăn>");
    return 1;
}

using var channel = GrpcChannel.ForAddress("http://localhost:55844");
var client = new KitchenService.KitchenServiceClient(channel);

try
{
    var reply = await client.OrderMealsAsync(
        new OrderMealsRequest { GroupName = args[0], MealCount = mealCount });
    Console.WriteLine($"Mã phiếu: {reply.TicketCode}");
    return 0;
}
catch (RpcException exception)
{
    Console.Error.WriteLine($"Không thể đặt suất ăn ({exception.StatusCode}): {exception.Status.Detail}");
    return 1;
}
