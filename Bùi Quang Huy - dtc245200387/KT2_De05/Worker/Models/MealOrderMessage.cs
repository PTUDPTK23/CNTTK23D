namespace Worker.Models;

/// <summary>
/// Payload JSON nhận từ hàng đợi RabbitMQ kitchen.orders.
/// </summary>
public sealed record MealOrderMessage(string TicketCode, string GroupName, int MealCount);
