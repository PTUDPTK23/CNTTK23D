using Grpc.Core;
using Grpc.Net.Client;
using Kitchen.Contracts;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (args.Length != 2 || !int.TryParse(args[1], out var mealCount))
{
    Console.Error.WriteLine("Cach chay: dotnet run --project Client -- \"Ten doan\" <so suat an>");
    return 1;
}
using var channel = GrpcChannel.ForAddress("http://localhost:5000");
var client = new MealService.MealServiceClient(channel);
try
{
    var reply = await client.OrderMealsAsync(new OrderMealsRequest
    {
        GroupName = args[0], MealCount = mealCount
    }, deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"Ma phieu: {reply.TicketId}");
    return 0;
}
catch (RpcException ex)
{
    Console.Error.WriteLine(ex.StatusCode switch
    {
        StatusCode.DeadlineExceeded => "Het han: dich vu chua tra loi trong 3 giay.",
        StatusCode.InvalidArgument => $"Du lieu khong hop le: {ex.Status.Detail}",
        _ => $"Loi gRPC ({ex.StatusCode}): {ex.Status.Detail}"
    });
    return 1;
}
