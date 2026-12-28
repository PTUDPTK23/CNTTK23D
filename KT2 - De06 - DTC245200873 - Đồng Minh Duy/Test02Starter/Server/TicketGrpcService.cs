using System.Text.Json;
using Grpc.Core;
using RabbitMQ.Client;
using Ticketing;

public sealed class TicketGrpcService(IChannel channel) : TicketService.TicketServiceBase
{
    public override async Task<TicketReply> RequestTickets(
        TicketRequest request,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.UnitName) || request.TicketCount < 1)
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "Tên đơn vị không được để trống và số vé phải lớn hơn 0."));
        }

        var ticketCode = $"TKT-{Guid.NewGuid():N}"[..16].ToUpperInvariant();
        var message = new TicketMessage(ticketCode, request.UnitName.Trim(), request.TicketCount);
        var body = JsonSerializer.SerializeToUtf8Bytes(message);

        await channel.QueueDeclareAsync(
            queue: "conference.tickets",
            durable: false,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: context.CancellationToken);

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: "conference.tickets",
            mandatory: false,
            basicProperties: new BasicProperties { ContentType = "application/json" },
            body: body,
            cancellationToken: context.CancellationToken);

        return new TicketReply { TicketCode = ticketCode };
    }

    private sealed record TicketMessage(string TicketCode, string UnitName, int TicketCount);
}
