using Grpc.Core;
using Kitchen.Grpc;
using Server.Models;

namespace Server.Services;

/// <summary>
/// Dịch vụ gRPC tiếp nhận yêu cầu đặt suất ăn và đẩy phiếu vào RabbitMQ.
/// </summary>
public sealed class KitchenOrderGrpcService : KitchenOrderService.KitchenOrderServiceBase
{
    private readonly IOrderPublisher _publisher;
    private readonly ILogger<KitchenOrderGrpcService> _logger;

    public KitchenOrderGrpcService(
        IOrderPublisher publisher,
        ILogger<KitchenOrderGrpcService> logger)
    {
        _publisher = publisher;
        _logger = logger;
    }

    public override async Task<OrderMealsReply> OrderMeals(OrderMealsRequest request, ServerCallContext context)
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

        var ticketCode = $"MP-{Guid.NewGuid().ToString("N")[..12].ToUpperInvariant()}";
        var message = new MealOrderMessage(ticketCode, request.GroupName, request.MealCount);

        try
        {
            await _publisher.PublishOrderAsync(message, context.CancellationToken);
        }
        catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
        {
            throw new RpcException(new Status(
                StatusCode.DeadlineExceeded,
                "Thao tác gửi phiếu bị hủy do hết thời gian chờ."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi gửi phiếu {TicketCode} lên RabbitMQ.", ticketCode);
            throw new RpcException(new Status(
                StatusCode.Unavailable,
                $"Không thể gửi phiếu lên RabbitMQ: {ex.Message}"));
        }

        _logger.LogInformation(
            "Đã tạo và gửi phiếu {TicketCode} cho đoàn '{GroupName}' ({MealCount} suất).",
            ticketCode,
            request.GroupName,
            request.MealCount);

        return new OrderMealsReply
        {
            TicketCode = ticketCode
        };
    }
}
