using System.Text.Json;
using Grpc.Core;
using Conference;
using RabbitMQ.Client;
namespace Server.Services;
public record TicketOrder(string TicketCode, string OrganizationName, int Quantity);
public class TicketRequestService(ILogger<TicketRequestService> logger)
    : Conference.TicketService.TicketServiceBase
{
    private const string QueueName = "conference.tickets";
    public override async Task<RequestTicketsReply> RequestTickets(
        RequestTicketsRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.OrganizationName))
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                "Tên đơn vị không được để trống."));
        if (request.Quantity < 1)
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                "Số vé phải lớn hơn hoặc bằng 1."));
        var ticketCode = Guid.NewGuid().ToString("N");
        var body = JsonSerializer.SerializeToUtf8Bytes(
            new TicketOrder(ticketCode, request.OrganizationName, request.Quantity));
        var ct = context.CancellationToken;
        try
        {
            var factory = new ConnectionFactory { HostName = "localhost" };
            await using var connection = await factory.CreateConnectionAsync(ct);
            var options = new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true);
            await using var channel = await connection.CreateChannelAsync(options, ct);
            await channel.QueueDeclareAsync(QueueName, durable: true,
                exclusive: false, autoDelete: false, cancellationToken: ct);
            await channel.BasicPublishAsync(
                exchange: "",               // default exchange
                routingKey: QueueName,
                mandatory: true,
                basicProperties: new BasicProperties { Persistent = true },
                body: body,
                cancellationToken: ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Không gửi được phiếu {TicketCode}", ticketCode);
            throw new RpcException(new Status(StatusCode.Unavailable,
                "Không kết nối hoặc không gửi được tới hàng đợi. Vui lòng thử lại."));
        }
        return new RequestTicketsReply { TicketCode = ticketCode };
    }
}
