namespace Worker.Models;

public sealed record TicketMessage(string TicketCode, string UnitName, int TicketCount);
