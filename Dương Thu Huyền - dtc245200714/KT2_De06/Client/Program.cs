using Conference.Contracts;
using Grpc.Core;
using Grpc.Net.Client;

if (args.Length != 2 || !int.TryParse(args[1], out var count))
{
    Console.WriteLine("Cách dùng: dotnet run -- \"Tên đơn vị\" số_vé");
    return;
}

using var channel = GrpcChannel.ForAddress( $"http://127.0.0.1:{Environment.GetEnvironmentVariable("TICKET_PORT") ?? "5080"}", new GrpcChannelOptions
{
    HttpHandler = new SocketsHttpHandler { UseProxy = false }
});
var client = new TicketService.TicketServiceClient(channel);
try
{
    var reply = await client.RequestTicketsAsync(
        new TicketRequest { UnitName = args[0], TicketCount = count },
        deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"Mã phiếu: {reply.TicketId}");
}
catch (RpcException ex)
{
    Console.WriteLine(ex.StatusCode switch
    {
        StatusCode.DeadlineExceeded => "Lời gọi đã hết hạn sau 3 giây.",
        StatusCode.InvalidArgument => $"Dữ liệu không hợp lệ: {ex.Status.Detail}",
        _ => $"Lỗi gRPC ({ex.StatusCode}): {ex.Status.Detail}"
    });
}


