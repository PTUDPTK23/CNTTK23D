using Conference.Contracts;
using Grpc.Core;
using Grpc.Net.Client;

Console.OutputEncoding = System.Text.Encoding.UTF8;

if (args.Length != 2 || !int.TryParse(args[1], out int count))
{
    Console.Error.WriteLine("Cách dùng: dotnet run --project Client -- \"Tên đơn vị\" số_vé");
    return;
}

string port = Environment.GetEnvironmentVariable("CONFERENCE_GRPC_PORT") ?? "5187";
using var channel = GrpcChannel.ForAddress($"http://localhost:{port}");
var client = new TicketService.TicketServiceClient(channel);
try
{
    var reply = await client.RequestTicketsAsync(new TicketRequest
    {
        OrganizationName = args[0],
        TicketCount = count
    }, deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"Mã phiếu: {reply.TicketCode}");
}
catch (RpcException ex)
{
    string message = ex.StatusCode switch
    {
        StatusCode.DeadlineExceeded => "Hết thời hạn 3 giây khi gọi dịch vụ.",
        StatusCode.InvalidArgument => $"Dữ liệu không hợp lệ: {ex.Status.Detail}",
        _ => $"Lỗi gRPC {ex.StatusCode}: {ex.Status.Detail}"
    };
    Console.Error.WriteLine(message);
    Environment.ExitCode = 1;
}
