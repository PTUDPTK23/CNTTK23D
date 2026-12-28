using Conference;
using Grpc.Core;
using Grpc.Net.Client;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (args.Length != 2 || !int.TryParse(args[1], out int count))
{
    Console.Error.WriteLine("Cách dùng: dotnet run --project Client -- \"Tên đơn vị\" <số vé>");
    return 1;
}

using var channel = GrpcChannel.ForAddress("http://127.0.0.1:5086");
var client = new TicketService.TicketServiceClient(channel);
try
{
    var reply = await client.RequestTicketsAsync(
        new TicketRequest { UnitName = args[0], TicketCount = count },
        deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"Mã phiếu: {reply.ReceiptCode}");
    return 0;
}
catch (RpcException ex)
{
    Console.Error.WriteLine(ex.StatusCode switch
    {
        StatusCode.DeadlineExceeded => "Hết thời hạn 3 giây chờ phản hồi.",
        StatusCode.InvalidArgument => $"Dữ liệu không hợp lệ: {ex.Status.Detail}",
        _ => $"{ex.StatusCode}: {ex.Status.Detail}"
    });
    return 1;
}
