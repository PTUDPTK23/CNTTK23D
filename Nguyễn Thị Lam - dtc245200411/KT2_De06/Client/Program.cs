using Grpc.Core;
using Grpc.Net.Client;
using Ticketing;

if (args.Length < 2)
{
    Console.WriteLine("Cách dùng: dotnet run -- \"Tên đơn vị\" <số vé>");
    return;
}

if (!int.TryParse(args[1], out int soVe))
{
    Console.WriteLine("Số vé phải là số nguyên.");
    return;
}

using var channel = GrpcChannel.ForAddress("http://localhost:5000");
var client = new TicketService.TicketServiceClient(channel);

var request = new TicketRequest
{
    UnitName = args[0],
    TicketCount = soVe
};

try
{
    var reply = await client.RequestTicketsAsync(
        request,
        deadline: DateTime.UtcNow.AddSeconds(3));

    Console.WriteLine($"Mã phiếu nhận được: {reply.TicketCode}");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("Lỗi: lời gọi đã hết thời gian chờ (quá 3 giây).");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Lỗi dữ liệu không hợp lệ: {ex.Status.Detail}");
}
catch (RpcException ex)
{
    Console.WriteLine($"Lỗi gRPC ({ex.StatusCode}): {ex.Status.Detail}");
}