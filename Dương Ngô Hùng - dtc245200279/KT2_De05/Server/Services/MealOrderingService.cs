using System.Text.Json;
using Grpc.Core;
using Kitchen.Contracts;
using RabbitMQ.Client;

namespace Server.Services;

public record MealOrder(string TicketId, string GroupName, int MealCount);

public class MealOrderingService(IConnection connection) : MealOrdering.MealOrderingBase
{
    private const string QueueName = "kitchen.orders";

    public override async Task<OrderMealsReply> OrderMeals(OrderMealsRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.GroupName))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Tên đoàn không được để trống."));
        if (request.MealCount < 1)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Số suất ăn phải từ 1 trở lên."));

        var order = new MealOrder(Guid.NewGuid().ToString(), request.GroupName, request.MealCount);
        var body = JsonSerializer.SerializeToUtf8Bytes(order);

        // Bật publisher confirm: BasicPublishAsync chỉ hoàn tất khi broker đã xác nhận nhận thông điệp.
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            context.CancellationToken);

        await channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: context.CancellationToken);

        // Default exchange ("") chuyển thông điệp tới hàng đợi có tên trùng routing key.
        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: QueueName,
            mandatory: true,
            basicProperties: new BasicProperties { ContentType = "application/json", Persistent = true },
            body: body,
            cancellationToken: context.CancellationToken);

        return new OrderMealsReply { TicketId = order.TicketId };
    }
}
