namespace Conference.Contracts;
public sealed record TicketMessage(string TicketId, string UnitName, int TicketCount);
public static class TicketQueue
{
    public const string Name = "conference.tickets";
}
