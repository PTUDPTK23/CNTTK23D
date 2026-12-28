using Grpc.Core;
using Grpc.Net.Client;
using MealOrders;

if (args.Length < 2 ||
    !int.TryParse(args[1], out int mealCount))
{
    Console.WriteLine(
        "Cach dung: dotnet run --project Client -- <TenDoan> <SoSuat>"
    );
    return;
}

string groupName = args[0];

using var channel = GrpcChannel.ForAddress(
    "http://localhost:5001"
);

var client = new MealOrdering.MealOrderingClient(channel);

try
{
    var reply = await client.OrderMealsAsync(
        new OrderMealsRequest
        {
            GroupName = groupName,
            MealCount = mealCount
        },
        deadline: DateTime.UtcNow.AddSeconds(3)
    );

    Console.WriteLine(
        $"Dat suat an thanh cong. Ma phieu: {reply.TicketId}"
    );
}
catch (RpcException ex)
{
    if (ex.StatusCode == StatusCode.DeadlineExceeded)
    {
        Console.WriteLine("Loi: Qua thoi gian 3 giay.");
    }
    else if (ex.StatusCode == StatusCode.InvalidArgument)
    {
        Console.WriteLine($"Loi du lieu: {ex.Status.Detail}");
    }
    else
    {
        Console.WriteLine(
            $"Loi gRPC: {ex.StatusCode} - {ex.Status.Detail}"
        );
    }
}
