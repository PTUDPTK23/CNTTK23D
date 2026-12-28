namespace Conference;

public class TicketMessage
{
    public const string QueueName = "conference.tickets";
    public string ReceiptCode { get; set; } = "";
    public string UnitName { get; set; } = "";
    public int TicketCount { get; set; }
}