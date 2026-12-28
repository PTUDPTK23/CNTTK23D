using Grpc.Core;
using Grpc.Net.Client;
using Ticketing;

if (args.Length != 2)
{
    Console.WriteLine("Cách dùng: dotnet run --project Client/Client.csproj -- \"Tên đơn vị\" <số-vé>");
    return;
}

var unitName = args[0];
if (!int.TryParse(args[1], out var ticketCount))
{
    Console.WriteLine("Số vé phải là số nguyên.");
    return;
}

using var grpcChannel = GrpcChannel.ForAddress("http://localhost:5000");
var client = new TicketService.TicketServiceClient(grpcChannel);

try
{
    var reply = await client.RequestTicketsAsync(
        new TicketRequest { UnitName = unitName, TicketCount = ticketCount },
        deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"Đăng ký thành công. Mã phiếu: {reply.TicketCode}");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Dữ liệu không hợp lệ: {ex.Status.Detail}");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("Hết thời gian chờ máy chủ (3 giây).");
}
catch (RpcException ex)
{
    Console.WriteLine($"Lỗi gRPC ({ex.StatusCode}): {ex.Status.Detail}");
}
