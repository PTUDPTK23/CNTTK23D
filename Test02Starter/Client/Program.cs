using Grpc.Core;
using Grpc.Net.Client;
using MealPrep.Contracts;

Console.Write("Nhap ten doan: ");
string teamName = Console.ReadLine() ?? string.Empty;

Console.Write("Nhap so suat an: ");
string countInput = Console.ReadLine() ?? "0";
int.TryParse(countInput, out int mealCount);

string serverAddress = "http://localhost:5000";
using var channel = GrpcChannel.ForAddress(serverAddress);
var client = new MealPrepService.MealPrepServiceClient(channel);

try
{
    var reply = await client.OrderMealsAsync(
        new OrderMealsRequest
        {
            TeamName = teamName,
            MealCount = mealCount
        },
        deadline: DateTime.UtcNow.AddSeconds(3));

    Console.WriteLine($"Dat thanh cong! Ma phieu nhan duoc: {reply.TicketCode}");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("[LOI TIMEOUT] Het thoi gian cho (DeadlineExceeded - qua 3 giay). Vui long thu lai sau.");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"[LOI DU LIEU] Du lieu khong hop le (InvalidArgument): {ex.Status.Detail}");
}
catch (RpcException ex)
{
    Console.WriteLine($"[LOI GRPC] {ex.StatusCode}: {ex.Status.Detail}");
}