using System.Text;
using Conference.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

Console.OutputEncoding = Encoding.UTF8;

if (args.Length != 2 || !int.TryParse(args[1], out var quantity))
{
    Console.WriteLine("sai cach dùng");
    return;
}
using var channel = GrpcChannel.ForAddress("http://localhost:5000");
var client = new TicketRequest.TicketRequestClient(channel);

try
{
    var reply = await client.RequestTicketsAsync(
        new TicketsRequest { Organization = args[0], Quantity = quantity },
        deadline: DateTime.UtcNow.AddSeconds(3));

    Console.WriteLine($"Mã phiếu: {reply.TicketCode}");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("lỗi hết hạn do máy chủ không phản hồi trong 3 giây.");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"lỗi dữ liệu: {ex.Status.Detail}");
}
catch (RpcException ex)
{
    Console.WriteLine($"lỗi gRPC khác ({ex.StatusCode}): {ex.Status.Detail}");
}
