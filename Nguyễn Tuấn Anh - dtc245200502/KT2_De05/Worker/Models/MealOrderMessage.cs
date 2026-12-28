namespace Worker.Models;

/// <summary>
/// Payload JSON của một phiếu đặt suất ăn đọc từ hàng đợi RabbitMQ.
/// </summary>
public sealed record MealOrderMessage(
    string TicketCode,
    string GroupName,
    int MealCount);
