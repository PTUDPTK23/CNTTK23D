namespace Conference.Messaging;

public sealed record TicketMessage(string TicketCode, string OrganizationName, int TicketCount)
{
    public const string QueueName = "conference.tickets";
}
