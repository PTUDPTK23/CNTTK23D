using ConferenceTickets;
using Grpc.Core;
using Grpc.Net.Client;

if (args.Length < 2)
{
    Console.WriteLine("Cách dùng: dotnet run -- <TenDonVi> <SoVe>");
    Console.WriteLine("Ví dụ: dotnet run -- \"Trường Đại học ABC\" 5");
    return;
}

var unitName = string.Join(" ", args[..^1]);
if (!int.TryParse(args[^1], out var ticketCount))
{
    Console.WriteLine("Số vé phải là số nguyên.");
    return;
}

using var channel = GrpcChannel.ForAddress("http://localhost:5000");
var client = new TicketService.TicketServiceClient(channel);

try
{
    var request = new TicketRequest
    {
        UnitName = unitName,
        TicketCount = ticketCount
    };

    var reply = await client.RequestTicketsAsync(
        request,
        deadline: DateTime.UtcNow.AddSeconds(3));

    Console.WriteLine($"Đăng ký thành công. Mã phiếu: {reply.TicketCode}");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("Lỗi: Yêu cầu hết thời gian chờ (deadline 3 giây).");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Lỗi dữ liệu: {ex.Status.Detail}");
}
catch (RpcException ex)
{
    Console.WriteLine($"Lỗi gRPC ({ex.StatusCode}): {ex.Status.Detail}");
}
