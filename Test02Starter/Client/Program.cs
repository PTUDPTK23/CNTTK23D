using Grpc.Net.Client;
using MealPrep.Contracts;

Console.Write("Nhap ten doan: ");
string teamName = Console.ReadLine() ?? string.Empty;

Console.Write("Nhap so suat an: ");
string countInput = Console.ReadLine() ?? "0";
int.TryParse(countInput, out int mealCount);

string serverAddress = "http://localhost:5000"; // Lát nữa chạy Server nếu hiện cổng khác thì sửa lại số 5000 này
using var channel = GrpcChannel.ForAddress(serverAddress);
var client = new MealPrepService.MealPrepServiceClient(channel);

var reply = await client.OrderMealsAsync(new OrderMealsRequest
{
    TeamName = teamName,
    MealCount = mealCount
});

Console.WriteLine($"Dat thanh cong! Ma phieu nhan duoc: {reply.TicketCode}");