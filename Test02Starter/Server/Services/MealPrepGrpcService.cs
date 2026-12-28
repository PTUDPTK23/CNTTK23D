using System.Text.Json;
using Grpc.Core;
using MealPrep.Contracts;

namespace Server.Services;

public class MealPrepGrpcService : MealPrepService.MealPrepServiceBase
{
    public override Task<OrderMealsReply> OrderMeals(OrderMealsRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.TeamName))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Ten doan khong duoc de trong hoac chi chua khoang trang."));

        if (request.MealCount < 1)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "So suat an phai lon hon hoac bang 1."));

        // Sinh mã phiếu mới và tạo thông điệp JSON
        string ticketCode = $"MEAL-{Guid.NewGuid().ToString("N")[..8].ToUpper()}";
        var payload = new
        {
            TicketCode = ticketCode,
            TeamName = request.TeamName.Trim(),
            MealCount = request.MealCount
        };
        string jsonMessage = JsonSerializer.Serialize(payload);
        Console.WriteLine($"[JSON] {jsonMessage}");

        // Trả về chính mã phiếu đó trong phản hồi gRPC
        return Task.FromResult(new OrderMealsReply { TicketCode = ticketCode });
    }
}