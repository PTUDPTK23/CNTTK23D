using System.Text.Json.Serialization;

namespace Test02Starter.Contracts;

public sealed class TicketEnvelope
{
    [JsonPropertyName("ticketId")]
    public string TicketId { get; init; } = string.Empty;

    [JsonPropertyName("organizationName")]
    public string OrganizationName { get; init; } = string.Empty;

    [JsonPropertyName("ticketCount")]
    public int TicketCount { get; init; }
}
