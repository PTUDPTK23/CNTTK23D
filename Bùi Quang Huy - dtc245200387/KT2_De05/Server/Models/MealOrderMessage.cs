namespace Server.Models;

/// <summary>
/// Payload JSON gửi qua hàng đợi RabbitMQ kitchen.orders.
/// </summary>
public sealed record MealOrderMessage(string TicketCode, string GroupName, int MealCount);
