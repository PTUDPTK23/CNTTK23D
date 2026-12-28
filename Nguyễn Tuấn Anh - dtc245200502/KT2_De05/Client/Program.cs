using System.Text;
using Grpc.Core;
using Grpc.Net.Client;
using Kitchen.Grpc;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

if (args.Any(arg => arg is "-h" or "--help"))
{
    Console.WriteLine("Cách dùng: Client <tên đoàn> <số suất ăn> [--server <url>]");
    Console.WriteLine("Ví dụ:    Client \"Đoàn KTX A\" 25");
    return 0;
}

var serverUrl = Environment.GetEnvironmentVariable("GRPC_SERVER_URL") ?? "http://localhost:5255";
var positionalArgs = new List<string>();

for (var i = 0; i < args.Length; i++)
{
    if (args[i] == "--server")
    {
        if (i + 1 >= args.Length)
        {
            Console.Error.WriteLine("Thiếu giá trị URL sau tùy chọn --server.");
            return 1;
        }

        serverUrl = args[++i];
    }
    else
    {
        positionalArgs.Add(args[i]);
    }
}

string groupName;
string? mealCountText;

if (positionalArgs.Count >= 2)
{
    groupName = positionalArgs.Count == 2
        ? positionalArgs[0]
        : string.Join(" ", positionalArgs.Take(positionalArgs.Count - 1));
    mealCountText = positionalArgs[^1];
}
else if (positionalArgs.Count == 1)
{
    Console.Error.WriteLine("Thiếu tham số. Vui lòng truyền đủ <tên đoàn> và <số suất ăn>, hoặc chạy không tham số để nhập tương tác.");
    Console.Error.WriteLine("Cách dùng: Client <tên đoàn> <số suất ăn> [--server <url>]");
    return 1;
}
else
{
    Console.Write("Nhập tên đoàn: ");
    groupName = Console.ReadLine() ?? string.Empty;
    Console.Write("Nhập số suất ăn: ");
    mealCountText = Console.ReadLine();
}

if (!int.TryParse(mealCountText, out var mealCount))
{
    Console.Error.WriteLine("Lỗi nhập liệu: Số suất ăn phải là một số nguyên hợp lệ.");
    return 1;
}

using var channel = GrpcChannel.ForAddress(serverUrl);
var client = new KitchenOrderService.KitchenOrderServiceClient(channel);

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

    Console.WriteLine($"Đặt suất ăn thành công! Mã phiếu: {reply.TicketCode}");
    return 0;
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    var detail = string.IsNullOrWhiteSpace(ex.Status.Detail) ? string.Empty : $" Chi tiết: {ex.Status.Detail}";
    Console.Error.WriteLine($"Lỗi hết hạn (DeadlineExceeded): Lời gọi vượt quá thời hạn 3 giây.{detail}");
    return 1;
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.Error.WriteLine($"Lỗi dữ liệu không hợp lệ (InvalidArgument): {ex.Status.Detail}");
    return 1;
}
catch (RpcException ex)
{
    var detail = string.IsNullOrWhiteSpace(ex.Status.Detail) ? ex.Message : ex.Status.Detail;
    Console.Error.WriteLine($"Lỗi gRPC ({ex.StatusCode}): {detail}");
    return 1;
}
