using System.Text.Json;
using Conference;
using Grpc.Core;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

public sealed class TicketGrpcService : TicketService.TicketServiceBase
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
        var body = JsonSerializer.SerializeToUtf8Bytes(ticket);
        var properties = new BasicProperties
        {
            ContentType = "application/json",
            MessageId = ticket.ReceiptId,
            Persistent = true
        };

        var token = context.CancellationToken;
        try
        {
            var factory = new ConnectionFactory { HostName = "localhost" };
            await using var connection = await factory.CreateConnectionAsync(token);
            var options = new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true);
            await using var channel = await connection.CreateChannelAsync(options, token);
            await channel.QueueDeclareAsync(
                queue: Ticket.QueueName, durable: true, exclusive: false,
                autoDelete: false, arguments: null, cancellationToken: token);
            await channel.BasicPublishAsync(
                exchange: string.Empty, routingKey: Ticket.QueueName,
                mandatory: true, basicProperties: properties, body: body,
                cancellationToken: token);
        }
        catch (RabbitMQClientException ex)
        {
            throw new RpcException(new Status(StatusCode.Unavailable,
                "Không gửi được phiếu qua RabbitMQ.", ex));
        }

        return new TicketReply { ReceiptId = ticket.ReceiptId };
    }
}
