using System.Text;
using ConferenceTickets;
using Grpc.Core;
using Grpc.Net.Client;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;

string unitName;
string? ticketCountInput;

if (args.Length >= 2)
{
    unitName = args[0];
    ticketCountInput = args[1];
}
else if (args.Length == 1)
{
    unitName = args[0];
    Console.Write("Nhập số vé: ");
    ticketCountInput = Console.ReadLine();
}
else
{
    Console.Write("Nhập tên đơn vị: ");
    unitName = Console.ReadLine() ?? string.Empty;
    Console.Write("Nhập số vé: ");
    ticketCountInput = Console.ReadLine();
}

if (!int.TryParse(ticketCountInput, out var ticketCount))
{
    Console.WriteLine("Số vé phải là một số nguyên hợp lệ.");
    return 1;
}

var serverUrl = Environment.GetEnvironmentVariable("GRPC_SERVER_URL")
    ?? (args.Length >= 3 ? args[2] : "http://localhost:5000");

using var channel = GrpcChannel.ForAddress(serverUrl);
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
    return 0;
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("Lỗi hết hạn (DeadlineExceeded): Quá thời gian chờ 3 giây khi gọi dịch vụ.");
    return 1;
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Lỗi dữ liệu (InvalidArgument): {ex.Status.Detail}");
    return 1;
}
catch (RpcException ex)
{
    Console.WriteLine($"Lỗi gRPC ({ex.StatusCode}): {ex.Status.Detail}");
    return 1;
}
