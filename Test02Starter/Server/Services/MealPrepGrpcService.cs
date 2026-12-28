using Grpc.Core;
using MealPrep.Contracts;

namespace Server.Services;

public class MealPrepGrpcService : MealPrepService.MealPrepServiceBase
{
    public override Task<OrderMealsReply> OrderMeals(OrderMealsRequest request, ServerCallContext context)
    {
        return Task.FromResult(new OrderMealsReply { TicketCode = "TEMP-000" });
    }
}