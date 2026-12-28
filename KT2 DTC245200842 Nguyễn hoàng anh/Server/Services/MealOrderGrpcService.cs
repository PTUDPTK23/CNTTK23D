using Grpc.Core;
using KitchenOrders.Grpc;
using RabbitMQ.Client.Exceptions;
using Server.Messaging;

namespace Server.Services;

public sealed class MealOrderGrpcService : MealOrderService.MealOrderServiceBase
{
    private readonly RabbitMqOrderPublisher _publisher;
    private readonly ILogger<MealOrderGrpcService> _logger;

    public MealOrderGrpcService(
        RabbitMqOrderPublisher publisher,
        ILogger<MealOrderGrpcService> logger)
    {
        _publisher = publisher;
        _logger = logger;
    }

    public override async Task<OrderMealsReply> OrderMeals(
        OrderMealsRequest request,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.GroupName))
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "Tên đoàn không được để trống hoặc chỉ chứa khoảng trắng."));
        }

        if (request.MealCount < 1)
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "Số suất ăn phải lớn hơn hoặc bằng 1."));
        }

        var ticketId = Guid.NewGuid().ToString("N");
        var groupName = request.GroupName.Trim();
        var message = new MealOrderMessage(ticketId, groupName, request.MealCount);

        try
        {
            await _publisher.PublishAsync(message, context.CancellationToken);
        }
        catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
        {
            throw new RpcException(new Status(
                StatusCode.Cancelled,
                "Yêu cầu đặt suất ăn đã bị hủy hoặc quá thời gian chờ."));
        }
        catch (Exception ex) when (ex is BrokerUnreachableException or OperationInterruptedException or PublishException)
        {
            _logger.LogError(ex, "Không thể gửi phiếu {TicketId} vào hàng đợi RabbitMQ.", ticketId);
            throw new RpcException(new Status(
                StatusCode.Unavailable,
                "Không thể kết nối hoặc gửi thông điệp tới RabbitMQ."));
        }

        _logger.LogInformation(
            "Đã gửi phiếu {TicketId} cho đoàn '{GroupName}' ({MealCount} suất).",
            ticketId,
            groupName,
            request.MealCount);

        return new OrderMealsReply
        {
            TicketId = ticketId
        };
    }
}
