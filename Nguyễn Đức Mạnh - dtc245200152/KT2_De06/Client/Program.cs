using Conference;
using Grpc.Core;
using Grpc.Net.Client;

Console.OutputEncoding = System.Text.Encoding.UTF8;

// Câu 3: nhận tên đơn vị và số vé từ dòng lệnh
if (args.Length != 2 || !int.TryParse(args[1], out var quantity))
{
    Console.WriteLine("Cách dùng: dotnet run --project Client -- \"<tên đơn vị>\" <số vé>");
    return;
}

using var channel = GrpcChannel.ForAddress("http://localhost:5099");
var client = new Ticketing.TicketingClient(channel);

try
{
    // Câu 9: deadline 3 giây
    var reply = await client.RequestTicketsAsync(
        new TicketRequest { Organization = args[0], Quantity = quantity },
        deadline: DateTime.UtcNow.AddSeconds(3));

    Console.WriteLine($"Mã phiếu: {reply.TicketCode}");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("Lỗi hết hạn: máy chủ không phản hồi trong 3 giây.");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Lỗi dữ liệu: {ex.Status.Detail}");
}
catch (RpcException ex)
{
    Console.WriteLine($"Lỗi gRPC {ex.StatusCode}: {ex.Status.Detail}");
}
