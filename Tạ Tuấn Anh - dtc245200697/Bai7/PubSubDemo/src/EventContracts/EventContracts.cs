// Hợp đồng sự kiện: tên exchange + routing key + cấu trúc dữ liệu.
namespace EventContracts;

public static class EventNames
{
    // Topic exchange là "bảng tin" trung tâm; publisher chỉ biết tên này.
    public const string Exchange = "demo.events";
}

public static class RoutingKeys
{
    // Khớp mẫu order.*
    public const string OrderCreated = "order.created";
    public const string OrderPaid = "order.paid";
    public const string OrderShipped = "order.shipped";

    // Khớp mẫu user.*
    public const string UserRegistered = "user.registered";
    public const string UserUpdated = "user.updated";

    public static readonly string[] All =
        [OrderCreated, OrderPaid, OrderShipped, UserRegistered, UserUpdated];
}

// Sự kiện là một sự thật đã xảy ra (thì quá khứ), không phải mệnh lệnh.
public sealed record DemoEvent(
    string EventId,             // định danh duy nhất, dùng để chống xử lý trùng
    string EventType,           // thường trùng routing key
    string Message,
    string Version,             // phiên bản cấu trúc sự kiện: "1.0", "2.0"
    DateTimeOffset Timestamp);
