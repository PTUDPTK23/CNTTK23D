using DormKitchen.Grpc;
using Grpc.Core;
using Server.Models;

namespace Server.Services;

/// <summary>
/// Dịch vụ gRPC tiếp nhận yêu cầu đặt suất ăn và đẩy phiếu vào RabbitMQ.
/// </summary>
public sealed class MealOrderGrpcService : MealOrderService.MealOrderServiceBase
{
    private readonly RabbitMqOrderPublisher _publisher;
    private readonly ILogger<MealOrderGrpcService> _logger;
    private readonly int _simulateDelayMs;

    public MealOrderGrpcService(
        RabbitMqOrderPublisher publisher,
        ILogger<MealOrderGrpcService> logger,
        IConfiguration configuration)
    {
        _publisher = publisher;
        _logger = logger;
        _simulateDelayMs = configuration.GetValue<int>("SimulateDelayMs");
    }

    public override async Task<OrderMealsReply> OrderMeals(OrderMealsRequest request, ServerCallContext context)
    {
        var groupName = request.GroupName.Trim('\uFEFF').Trim();
        if (string.IsNullOrWhiteSpace(groupName))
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

        if (_simulateDelayMs > 0)
        {
            await Task.Delay(_simulateDelayMs, context.CancellationToken);
        }

        var ticketCode = $"PH-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        var message = new MealOrderMessage(ticketCode, groupName, request.MealCount);

        try
        {
            await _publisher.PublishOrderAsync(message, context.CancellationToken);
        }
        catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
        {
            throw new RpcException(new Status(
                StatusCode.DeadlineExceeded,
                "Yêu cầu bị hủy do vượt quá thời hạn xử lý."));
        }
        catch (Exception ex) when (ex is not RpcException)
        {
            _logger.LogError(ex, "Không thể gửi phiếu {TicketCode} tới RabbitMQ.", ticketCode);
            throw new RpcException(new Status(
                StatusCode.Unavailable,
                $"Không thể gửi phiếu tới RabbitMQ: {ex.Message}"));
        }

        _logger.LogInformation(
            "Đã tạo và gửi phiếu {TicketCode} cho đoàn '{GroupName}' ({MealCount} suất).",
            ticketCode,
            groupName,
            request.MealCount);

        return new OrderMealsReply
        {
            TicketCode = ticketCode
        };
    }
}
