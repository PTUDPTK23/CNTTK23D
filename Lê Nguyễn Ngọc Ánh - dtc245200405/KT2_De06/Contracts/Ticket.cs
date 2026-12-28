namespace Conference;

public sealed record Ticket(string ReceiptId, string Organization, int TicketCount)
{
    public const string QueueName = "conference.tickets";
}
