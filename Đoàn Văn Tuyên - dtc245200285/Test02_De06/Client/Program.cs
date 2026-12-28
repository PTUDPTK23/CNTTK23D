using System.Net.Http;
using Grpc.Core;
using Grpc.Net.Client;
using ConferenceTickets;

if (args.Length < 2 || !int.TryParse(args[1], out var ticketCount))
{
    Console.WriteLine("Cách dùng: dotnet run -- <ten-don-vi> <so-ve> [grpc-address]");
    return 2;
}

var organizationName = args[0];
var address = args.Length > 2 ? args[2] : "http://localhost:5001";

using var channel = GrpcChannel.ForAddress(address, new GrpcChannelOptions
{
    HttpHandler = new SocketsHttpHandler { EnableMultipleHttp2Connections = true }
});
var client = new TicketService.TicketServiceClient(channel);

try
{
    var reply = await client.RequestTicketsAsync(
        new TicketRequest { OrganizationName = organizationName, TicketCount = ticketCount },
        deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"Mã phiếu: {reply.TicketId}");
    return 0;
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("Yêu cầu hết thời gian chờ (deadline 3 giây).");
    return 1;
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Dữ liệu không hợp lệ: {ex.Status.Detail}");
    return 1;
}
catch (RpcException ex)
{
    Console.WriteLine($"Lỗi gRPC ({ex.StatusCode}): {ex.Status.Detail}");
    return 1;
}
