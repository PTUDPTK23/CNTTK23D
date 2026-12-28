using Grpc.Core;
using Grpc.Net.Client;
using Test02Starter.Contracts;

if (args.Length != 2)
{
    Console.Error.WriteLine("Cách dùng: Client <tên-đơn-vị> <số-vé>");
    return 1;
}

if (!int.TryParse(args[1], out var ticketCount))
{
    Console.Error.WriteLine("Số vé phải là một số nguyên.");
    return 1;
}

var organizationName = args[0];
var serverAddress = Environment.GetEnvironmentVariable("TICKET_SERVER_URL")
    ?? "http://localhost:5000";

AppContext.SetSwitch(
    "System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport",
    true);

using var channel = GrpcChannel.ForAddress(serverAddress);
var client = new TicketService.TicketServiceClient(channel);

try
{
    var reply = await client.RequestTicketsAsync(
        new TicketRequest
        {
            OrganizationName = organizationName,
            TicketCount = ticketCount
        },
        deadline: DateTime.UtcNow.AddSeconds(3));

    Console.WriteLine($"Mã phiếu: {reply.TicketId}");
    return 0;
}
catch (RpcException exception) when (exception.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.Error.WriteLine("Yêu cầu hết thời hạn 3 giây.");
    return 2;
}
catch (RpcException exception) when (exception.StatusCode == StatusCode.InvalidArgument)
{
    Console.Error.WriteLine($"Dữ liệu không hợp lệ: {exception.Status.Detail}");
    return 2;
}
catch (RpcException exception)
{
    Console.Error.WriteLine($"Lỗi gRPC ({exception.StatusCode}): {exception.Status.Detail}");
    return 2;
}
