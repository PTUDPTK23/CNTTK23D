namespace Test02.Contracts;

public static class QueueNames
{
    public const string KitchenOrders = "kitchen.orders";
}

public sealed record MealOrder(string TicketId, string GroupName, int MealCount);
