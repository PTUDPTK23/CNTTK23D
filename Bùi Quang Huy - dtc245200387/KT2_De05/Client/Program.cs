using System.Text;
using DormKitchen.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

var utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
Console.OutputEncoding = utf8NoBom;
Console.InputEncoding = utf8NoBom;

if (args.Length == 1 && (args[0] == "--help" || args[0] == "-h"))
{
    PrintUsage();
    return 0;
}

string groupName;
string mealCountInput;

if (args.Length >= 2)
{
    groupName = args[0];
    mealCountInput = args[1];
}
else if (args.Length == 0)
{
    Console.Write("Nhập tên đoàn: ");
    groupName = (Console.ReadLine() ?? string.Empty).TrimStart('\uFEFF');

    Console.Write("Nhập số suất ăn: ");
    mealCountInput = (Console.ReadLine() ?? string.Empty).TrimStart('\uFEFF');
}
else
{
    PrintUsage();
    return 1;
}

if (!int.TryParse(mealCountInput, out var mealCount))
{
    Console.Error.WriteLine($"Số suất ăn '{mealCountInput}' không phải là số nguyên hợp lệ.");
    return 1;
}

var serverUrl = args.Length >= 3
    ? args[2]
    : Environment.GetEnvironmentVariable("GRPC_SERVER_URL") ?? "http://localhost:5000";

using var channel = GrpcChannel.ForAddress(serverUrl);
var client = new MealOrderService.MealOrderServiceClient(channel);

var request = new OrderMealsRequest
{
    GroupName = groupName,
    MealCount = mealCount
};

try
{
    var reply = await client.OrderMealsAsync(
        request,
        deadline: DateTime.UtcNow.AddSeconds(3));

    Console.WriteLine($"Đặt suất ăn thành công. Mã phiếu: {reply.TicketCode}");
    return 0;
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.Error.WriteLine($"[Lỗi hết hạn - DeadlineExceeded] Lời gọi vượt quá thời hạn 3 giây: {ex.Status.Detail}");
    return 2;
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.Error.WriteLine($"[Lỗi dữ liệu - InvalidArgument] Yêu cầu không hợp lệ: {ex.Status.Detail}");
    return 3;
}
catch (RpcException ex)
{
    Console.Error.WriteLine($"[Lỗi gRPC - {ex.StatusCode}] {ex.Status.Detail}");
    return 4;
}

static void PrintUsage()
{
    Console.WriteLine("Cách dùng:");
    Console.WriteLine("  dotnet run --project Client -- \"<Tên đoàn>\" <Số suất ăn> [ServerUrl]");
    Console.WriteLine("  Hoặc chạy không tham số để nhập trực tiếp từ bàn phím.");
}
