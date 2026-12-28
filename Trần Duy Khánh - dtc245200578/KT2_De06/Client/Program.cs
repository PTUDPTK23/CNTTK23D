
using ConferenceTickets;
using Grpc.Core;
using Grpc.Net.Client;

if (args.Length < 2)
{
    Console.WriteLine("Cach dung:");
    Console.WriteLine("dotnet run -- <TenDonVi> <SoVe>");
    return;
}

string unitName = args[0];

if (!int.TryParse(args[1], out int ticketCount))
{
    Console.WriteLine("So ve phai la so nguyen!");
    return;
}

using var channel = GrpcChannel.ForAddress(
    "http://localhost:5000");

var client = new TicketService.TicketServiceClient(channel);

var request = new TicketRequest
{
    UnitName = unitName,
    TicketCount = ticketCount
};

try
{
    Console.WriteLine("Dang gui yeu cau cap ve...");

    var reply = await client.RequestTicketsAsync(
        request,
        deadline: DateTime.UtcNow.AddSeconds(3));

    Console.WriteLine($"Ma phieu: {reply.TicketId}");
}
catch (RpcException ex) when (
    ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("Loi: Yeu cau qua han 3 giay!");
}
catch (RpcException ex) when (
    ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Loi du lieu: {ex.Status.Detail}");
}
catch (RpcException ex)
{
    Console.WriteLine(
        $"Loi gRPC: {ex.StatusCode} - {ex.Status.Detail}");
}
