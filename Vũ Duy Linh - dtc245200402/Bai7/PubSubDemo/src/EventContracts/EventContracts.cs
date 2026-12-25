// ===== MÃ NGUỒN 7.1: EVENT CONTRACT =====

namespace EventContracts;

// Tên Exchange
public static class EventNames
{
    public const string Exchange = "demo.events";
}

// Các Routing Key
public static class RoutingKeys
{
    // Sự kiện về đơn hàng
    public const string OrderCreated = "order.created";
    public const string OrderPaid = "order.paid";
    public const string OrderShipped = "order.shipped";

    // Sự kiện về người dùng
    public const string UserRegistered = "user.registered";
    public const string UserUpdated = "user.updated";

    // Danh sách tất cả Routing Key
    public static readonly string[] All =
    [
        OrderCreated,
        OrderPaid,
        OrderShipped,
        UserRegistered,
        UserUpdated
    ];
}

// Cấu trúc dữ liệu của một sự kiện
public sealed record DemoEvent(
    string EventId,
    string EventType,
    string Message,
    string Version,
    DateTimeOffset Timestamp
);