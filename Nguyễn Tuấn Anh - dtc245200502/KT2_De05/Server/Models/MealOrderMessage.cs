namespace Server.Models;

/// <summary>
/// Payload JSON đại diện cho một phiếu đặt suất ăn gửi qua RabbitMQ.
/// </summary>
public sealed record MealOrderMessage(
    string TicketCode,
    string GroupName,
    int MealCount);
