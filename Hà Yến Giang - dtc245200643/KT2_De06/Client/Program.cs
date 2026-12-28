using Conference;
using Grpc.Core;
using Grpc.Net.Client;
var name = args[0];
var quantity = int.Parse(args[1]);
using var channel = GrpcChannel.ForAddress("http://localhost:5000");
var client = new TicketService.TicketServiceClient(channel);
try
{
    var reply = await client.RequestTicketsAsync(
        new RequestTicketsRequest { OrganizationName = name, Quantity = quantity },
        deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"Mã phiếu: {reply.TicketCode}");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("Lỗi hết hạn: máy chủ không trả lời trong 3 giây.");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Lỗi dữ liệu: {ex.Status.Detail}");
}
catch (RpcException ex)
{
    Console.WriteLine($"Lỗi khác: {ex.StatusCode}");
}