using System.Text.Json;
using Grpc.Core;
using Kttx2.Grpc;
using RabbitMQ.Client;

namespace Kttx2;

public class MealOrderService(IConnection connection) : MealService.MealServiceBase
{
    public override async Task<OrderMealsReply> OrderMeals(
        OrderMealsRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.GroupName))
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                "Tên đoàn không được để trống."));
        if (request.MealCount < 1)
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                "Số suất ăn phải từ 1 trở lên."));

        var ticket = new MealTicket(Guid.NewGuid().ToString("N"),
            request.GroupName.Trim(), request.MealCount);
        var body = JsonSerializer.SerializeToUtf8Bytes(ticket);
        var token = context.CancellationToken;

        // Mỗi lời gọi dùng kênh riêng. Chờ RabbitMQ xác nhận trước khi trả mã phiếu.
        var options = new CreateChannelOptions(publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);
        await using var channel = await connection.CreateChannelAsync(options, token);
        await Kitchen.DeclareQueueAsync(channel, token);
        await channel.BasicPublishAsync(exchange: "", routingKey: Kitchen.QueueName,
            mandatory: true, basicProperties: new BasicProperties
            {
                ContentType = "application/json",
                Persistent = true
            }, body: body, cancellationToken: token);

        return new OrderMealsReply { TicketId = ticket.TicketId };
    }
}
