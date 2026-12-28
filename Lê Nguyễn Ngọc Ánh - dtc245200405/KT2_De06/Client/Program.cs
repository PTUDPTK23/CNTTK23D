using Conference;
using Grpc.Core;
using Grpc.Net.Client;

if (args.Length != 2 || !int.TryParse(args[1], out var count))
{
    Console.Error.WriteLine("Cách dùng: Client \"Tên đơn vị\" <số vé nguyên>");
    return 1;
}

using var channel = GrpcChannel.ForAddress("http://localhost:5200");
var client = new TicketService.TicketServiceClient(channel);
try
{
    var reply = await client.RequestTicketsAsync(new TicketRequest
    {
        Organization = args[0],
        TicketCount = count
    }, deadline: DateTime.UtcNow.AddSeconds(3));

    Console.WriteLine($"Mã phiếu: {reply.ReceiptId}");
    return 0;
}
catch (RpcException ex)
{
    var message = ex.StatusCode switch
    {
        StatusCode.DeadlineExceeded => "Hết thời hạn chờ 3 giây.",
        StatusCode.InvalidArgument => $"Dữ liệu không hợp lệ: {ex.Status.Detail}",
        _ => $"Lỗi gRPC {ex.StatusCode}: {ex.Status.Detail}"
    };
    Console.Error.WriteLine(message);
    return 1;
}
