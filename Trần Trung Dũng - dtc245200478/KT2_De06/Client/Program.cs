using System.Text;
using Conference.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

Console.OutputEncoding = Encoding.UTF8;
if (args.Length < 2 || !int.TryParse(args[^1], out int ticketCount))
{
    Console.Error.WriteLine("Cách dùng: dotnet run --project Client -- \"Tên đơn vị\" 5");
    return 1;
}

using var channel = GrpcChannel.ForAddress("http://localhost:5000");
var client = new TicketService.TicketServiceClient(channel);
var request = new TicketRequest
{
    Organization = string.Join(" ", args[..^1]),
    TicketCount = ticketCount
};

try
{
    var reply = await client.RequestTicketsAsync(request, deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"Mã phiếu: {reply.TicketId}");
    return 0;
}
catch (RpcException ex)
{
    Console.Error.WriteLine(ex.StatusCode switch
    {
        StatusCode.DeadlineExceeded => "Hết thời hạn chờ phản hồi sau 3 giây.",
        StatusCode.InvalidArgument => $"Dữ liệu không hợp lệ: {ex.Status.Detail}",
        _ => $"Lỗi gRPC ({ex.StatusCode}): {ex.Status.Detail}"
    });
    return 1;
}
