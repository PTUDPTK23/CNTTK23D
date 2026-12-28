using ConferenceTickets;
using Grpc.Core;
using Server.Models;

namespace Server.Services;

public sealed class TicketServiceImpl : TicketService.TicketServiceBase
{
    private readonly RabbitMqTicketPublisher _publisher;
    private readonly ILogger<TicketServiceImpl> _logger;

    public TicketServiceImpl(RabbitMqTicketPublisher publisher, ILogger<TicketServiceImpl> logger)
    {
        _publisher = publisher;
        _logger = logger;
    }

    public override async Task<TicketReply> RequestTickets(TicketRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.UnitName) || request.TicketCount < 1)
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "Tên đơn vị không được trống hoặc chỉ chứa khoảng trắng, và số vé phải lớn hơn hoặc bằng 1."));
        }

        var ticketCode = $"VE-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        var unitName = request.UnitName.Trim();

        var message = new TicketMessage(ticketCode, unitName, request.TicketCount);
        await _publisher.PublishAsync(message, context.CancellationToken);

        _logger.LogInformation(
            "Đã cấp mã phiếu {TicketCode} cho đơn vị '{UnitName}' ({TicketCount} vé).",
            ticketCode,
            unitName,
            request.TicketCount);

        return new TicketReply
        {
            TicketCode = ticketCode
        };
    }
}
