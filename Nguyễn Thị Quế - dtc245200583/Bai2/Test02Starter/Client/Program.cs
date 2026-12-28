using ConferenceTickets;
using Grpc.Core;
using Grpc.Net.Client;

if (args.Length != 2 || !int.TryParse(args[1], out var ticketCount))
{
    Console.WriteLine("Usage: Client <organization name> <ticket count>");
    return;
}

using var channel = GrpcChannel.ForAddress("http://localhost:51908");
var client = new TicketService.TicketServiceClient(channel);
try
{
    var reply = await client.RequestTicketsAsync(
        new TicketRequest { OrganizationName = args[0], TicketCount = ticketCount },
        deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"Ticket code: {reply.TicketCode}");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("Request timed out after 3 seconds.");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Invalid data: {ex.Status.Detail}");
}
catch (RpcException ex)
{
    Console.WriteLine($"gRPC error ({ex.StatusCode}): {ex.Status.Detail}");
}