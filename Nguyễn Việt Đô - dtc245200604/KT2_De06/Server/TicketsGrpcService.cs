using System.Text.Json;
using Conference;
using Grpc.Core;
using RabbitMQ.Client;

public class TicketsGrpcService : TicketService.TicketServiceBase
{
    public override async Task<TicketReply> RequestTickets(TicketRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.UnitName) || request.TicketCount < 1)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "tên đơn vị không được trống và số vé phải từ 1"));

        var ticket = new TicketMessage
        {
            ReceiptCode = Guid.NewGuid().ToString(),
            UnitName = request.UnitName,
            TicketCount = request.TicketCount
        };

        var factory = new ConnectionFactory { HostName = "localhost" };
        var token = context.CancellationToken;
        await using var connection = await factory.CreateConnectionAsync(token);

        var options = new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true);
        await using var channel = await connection.CreateChannelAsync(options, token);
        await channel.QueueDeclareAsync(TicketMessage.QueueName, durable: true, exclusive: false, autoDelete: false, cancellationToken: token);
        await channel.BasicPublishAsync(exchange: "", routingKey: TicketMessage.QueueName, mandatory: true,
            body: JsonSerializer.SerializeToUtf8Bytes(ticket), cancellationToken: token);

        return new TicketReply { ReceiptCode = ticket.ReceiptCode };
    }
}