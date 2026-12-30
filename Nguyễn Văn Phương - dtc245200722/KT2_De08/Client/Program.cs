using Grpc.Core;
using Grpc.Net.Client;
using Workshop.Contracts;

// Cach chay: dotnet run --project Client -- <ma mat hang> <so luong>
if (args.Length != 2 || !int.TryParse(args[1], out var quantity))
{
    Console.WriteLine("Cach dung: dotnet run --project Client -- <ma mat hang> <so luong (so nguyen)>");
    return 1;
}

using var channel = GrpcChannel.ForAddress("http://localhost:5080");
var client = new MaterialsService.MaterialsServiceClient(channel);

try
{
    var reply = await client.IssueMaterialsAsync(
        new IssueMaterialsRequest { ItemCode = args[0], Quantity = quantity },
        deadline: DateTime.UtcNow.AddSeconds(3)); // deadline phai la gio UTC

    Console.WriteLine($"Da lap phieu. Ma phieu: {reply.TicketId}");
    return 0;
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine("Loi het han: dich vu khong tra loi trong 3 giay.");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Loi du lieu: {ex.Status.Detail}");
}
catch (RpcException ex)
{
    Console.WriteLine($"Loi gRPC khac ({ex.StatusCode}): {ex.Status.Detail}");
}
return 1;
