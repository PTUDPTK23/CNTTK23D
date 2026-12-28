using Conference;
using Grpc.Core;

using RabbitMQ.Client.Exceptions;

public sealed class TicketGrpcService(TicketPublisher publisher) : TicketService.TicketServiceBase
{
    public override async Task<TicketReply> RequestTickets(
        TicketRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.Organization))
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                "Tên đơn vị không được để trống."));

        if (request.TicketCount < 1)
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                "Số vé phải từ 1 trở lên."));

        var ticket = new Ticket(Guid.NewGuid().ToString("N"),
            request.Organization.Trim(), request.TicketCount);
        try
        {
            await publisher.PublishAsync(ticket, context.CancellationToken);
        }
        catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (TimeoutException ex)
        {
            throw new RpcException(new Status(StatusCode.Unavailable,
                "RabbitMQ không phản hồi kịp.", ex));
        }
        catch (RabbitMQClientException ex)
        {
            throw new RpcException(new Status(StatusCode.Unavailable,
                "Không gửi được phiếu qua RabbitMQ.", ex));
        }

        return new TicketReply { ReceiptId = ticket.ReceiptId };
    }
}
