using System.Text.Json;
using Conference.Grpc;
using Grpc.Core;
using RabbitMQ.Client;

namespace Server;

public record TicketMessage(string TicketCode, string Organization, int Quantity);

public class TicketRequestService(IConnection connection) : TicketRequest.TicketRequestBase
{
    private const string QueueName = "conference.tickets";

    public override async Task<TicketsReply> RequestTickets(
        TicketsRequest request, ServerCallContext context)
    {
    
        if (string.IsNullOrWhiteSpace(request.Organization))
            throw new RpcException(new Status(
                StatusCode.InvalidArgument, "tên đơn vị không được để trống"));
        if (request.Quantity < 1)
            throw new RpcException(new Status(
                StatusCode.InvalidArgument, "số vé phải >1"));
        var ticketCode = Guid.NewGuid().ToString();
        var message = new TicketMessage(ticketCode, request.Organization, request.Quantity);
        var body = JsonSerializer.SerializeToUtf8Bytes(message);
        var channelOptions = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);
        await using var channel = await connection.CreateChannelAsync(
            channelOptions, context.CancellationToken);
        await channel.QueueDeclareAsync(
            queue: QueueName, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: context.CancellationToken);
        await channel.BasicPublishAsync(
            exchange: "", routingKey: QueueName, body: body,
            cancellationToken: context.CancellationToken);
        return new TicketsReply { TicketCode = ticketCode };
    }
}
