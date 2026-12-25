namespace EventContracts;

public static class EventNames
{
    public const string Exchange = "demo.events";
    public static readonly string[] Keys =
        ["order.created", "order.paid", "order.cancelled", "user.registered", "user.updated"];
}

public record DemoEvent(string EventId, string Message, string Version);
