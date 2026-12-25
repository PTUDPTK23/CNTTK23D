namespace EventContracts;

public static class EventNames
{
    public const string Exchange = "demo.events";
}

public static class RoutingKeys
{
    // order.* — mọi sự kiện về đơn hàng
    public const string OrderCreated = "order.created";
    public const string OrderPaid = "order.paid";
    public const string OrderShipped = "order.shipped";

    // user.* — mọi sự kiện về người dùng
    public const string UserRegistered = "user.registered";
    public const string UserUpdated = "user.updated";
}

public sealed record DemoEvent(
    string EventId,
    string EventType,
    string Message,
    string Version,
    DateTimeOffset Timestamp);