using System.Text;
using Grpc.Core;
using Grpc.Net.Client;
using Tickets.Grpc;

Console.OutputEncoding = Encoding.UTF8;

if (args.Length < 2)
{
    Console.WriteLine("Cách dùng: dotnet run --project Client -- \"<tên đơn vị>\" <số vé> [địa chỉ gRPC server]");
    Console.WriteLine("Ví dụ:     dotnet run --project Client -- \"Khoa CNTT\" 5");
    return 1;
}

var unitName = args[0];

if (!int.TryParse(args[1], out var quantity))
{
    Console.WriteLine($"Số vé không hợp lệ: '{args[1]}'. Vui lòng nhập một số nguyên.");
    return 1;
}

var serverAddress = args.Length >= 3
    ? args[2]
    : Environment.GetEnvironmentVariable("GRPC_SERVER_URL") ?? "http://localhost:5000";

using var channel = GrpcChannel.ForAddress(serverAddress);
var client = new TicketService.TicketServiceClient(channel);

var request = new TicketRequest
{
    UnitName = unitName,
    Quantity = quantity
};

try
{
    var reply = await client.RequestTicketsAsync(
        request,
        deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"Đăng ký vé thành công. Mã phiếu: {reply.TicketCode}");
    return 0;
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine($"Lỗi hết hạn (DeadlineExceeded): Yêu cầu vượt quá thời hạn 3 giây. Chi tiết: {ex.Status.Detail}");
    return 1;
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Lỗi dữ liệu không hợp lệ (InvalidArgument): {ex.Status.Detail}");
    return 1;
}
catch (RpcException ex)
{
    Console.WriteLine($"Lỗi gRPC ({ex.StatusCode}): {ex.Status.Detail}");
    return 1;
}
