using Grpc.Core;
using Test02.Grpc;
using Test02.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using System.Text.Json;

namespace Server.Services;

public sealed class KitchenService(ConnectionFactory factory, ILogger<KitchenService> logger)
    : MealOrdering.MealOrderingBase
{
    public override async Task<OrderMealsReply> OrderMeals(
        OrderMealsRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.GroupName))
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument, "Tên đoàn không được để trống."));
        }

        if (request.MealCount < 1)
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument, "Số suất ăn phải từ 1 trở lên."));
        }

        var order = new MealOrder(Guid.NewGuid().ToString("N"), request.GroupName, request.MealCount);

        try
        {
            await PublishAsync(order, context.CancellationToken);
        }
        catch (Exception ex) when (ex is BrokerUnreachableException or OperationInterruptedException
                                   or PublishException or IOException or TimeoutException)
        {
            logger.LogError(ex, "Lỗi gửi phiếu {TicketId} tới RabbitMQ.", order.TicketId);
            throw new RpcException(new Status(StatusCode.Unavailable, "Chưa xác nhận được phiếu với RabbitMQ."));
        }

        return new OrderMealsReply { TicketId = order.TicketId };
    }

    private async Task PublishAsync(MealOrder order, CancellationToken ct)
    {
        await using var connection = await factory.CreateConnectionAsync(ct);
        var options = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);
        await using var channel = await connection.CreateChannelAsync(options, ct);

        await channel.QueueDeclareAsync(QueueNames.KitchenOrders, durable: true,
            exclusive: false, autoDelete: false, arguments: null, cancellationToken: ct);

        var properties = new BasicProperties
        {
            ContentType = "application/json",
            MessageId = order.TicketId,
            Persistent = true
        };
        var body = JsonSerializer.SerializeToUtf8Bytes(order);

        await channel.BasicPublishAsync(exchange: string.Empty, routingKey: QueueNames.KitchenOrders,
            mandatory: true, basicProperties: properties, body: body, cancellationToken: ct);
    }
}
