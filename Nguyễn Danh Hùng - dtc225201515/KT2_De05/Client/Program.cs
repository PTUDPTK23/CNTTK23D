using System.Text;
using Grpc.Core;
using Grpc.Net.Client;
using Kttx2.Grpc;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;
Console.WriteLine("KTTX2 | Nguyễn Danh Hùng | Đề số 5 - Chuẩn bị suất ăn");

string groupName;
string? quantity;
if (args.Length == 0)
{
    Console.Write("Tên đoàn: ");
    groupName = Console.ReadLine() ?? "";
    Console.Write("Số suất ăn: ");
    quantity = Console.ReadLine();
}
else if (args.Length >= 2)
{
    groupName = string.Join(" ", args[..^1]);
    quantity = args[^1];
}
else
{
    Console.Error.WriteLine("Cách dùng: dotnet run --project Client -- \"Đoàn A\" 15");
    return 1;
}

if (!int.TryParse(quantity, out int mealCount))
{
    Console.Error.WriteLine("Số suất ăn phải là số nguyên.");
    return 1;
}

using var channel = GrpcChannel.ForAddress("http://localhost:5055");
var client = new MealService.MealServiceClient(channel);
try
{
    var reply = await client.OrderMealsAsync(new OrderMealsRequest
    {
        GroupName = groupName,
        MealCount = mealCount
    }, deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"Mã phiếu: {reply.TicketId}");
    return 0;
}
catch (RpcException ex)
{
    Console.Error.WriteLine(ex.StatusCode switch
    {
        StatusCode.DeadlineExceeded => "Hết thời gian chờ sau 3 giây (DeadlineExceeded).",
        StatusCode.InvalidArgument => $"Dữ liệu không hợp lệ (InvalidArgument): {ex.Status.Detail}",
        StatusCode.Unavailable => "Không thể kết nối dịch vụ. Hãy kiểm tra Server.",
        _ => $"Lỗi gRPC ({ex.StatusCode}): {ex.Status.Detail}"
    });
    return 1;
}
