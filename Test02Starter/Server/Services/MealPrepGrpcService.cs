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

        return Task.FromResult(new OrderMealsReply { TicketCode = "TEMP-000" });
    }
}