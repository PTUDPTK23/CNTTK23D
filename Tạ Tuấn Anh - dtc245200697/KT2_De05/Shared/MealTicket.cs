namespace Meals;
public record MealTicket(string TicketCode, string GroupName, int MealCount);
public static class Kitchen
{
    public const string Queue = "kitchen.orders";
}
