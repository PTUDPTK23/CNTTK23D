namespace EventContracts;

public static class EventNames
{
    public const string Exchange = "demo.events";
}

public static class RoutingKeys
{
    public static readonly string[] All =
        ["order.created", "order.paid", "order.shipped", "user.registered", "user.updated"];
}

public sealed record DemoEvent(string EventId, string EventType, string Message, string Version, DateTimeOffset Timestamp);
