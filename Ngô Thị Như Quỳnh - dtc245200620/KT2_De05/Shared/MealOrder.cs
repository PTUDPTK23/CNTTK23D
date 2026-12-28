namespace Kitchen.Messaging;

internal sealed record MealOrder(string TicketCode, string GroupName, int MealCount)
{
    public const string QueueName = "kitchen.orders";
}
