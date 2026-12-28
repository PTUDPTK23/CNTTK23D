using Grpc.Core;
using Grpc.Net.Client;
using MealSystem;

Console.Write("Nhap ten doan: ");
string groupName = Console.ReadLine() ?? string.Empty;

Console.Write("Nhap so suat an: ");
string? countInput = Console.ReadLine();
int.TryParse(countInput, out int mealCount);

using var channel = GrpcChannel.ForAddress("http://localhost:5000");
var client = new MealService.MealServiceClient(channel);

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

    Console.WriteLine($"Dat suat an thanh cong! Ma phieu: {reply.TicketId}");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("Loi: Het han xu ly (Deadline 3 giay).");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Loi du lieu (InvalidArgument): {ex.Status.Detail}");
}
catch (RpcException ex)
{
    Console.WriteLine($"Loi gRPC ({ex.StatusCode}): {ex.Status.Detail}");
}
