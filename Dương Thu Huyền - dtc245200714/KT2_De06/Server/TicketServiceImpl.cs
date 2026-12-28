using System.Text.Json;
using Conference.Contracts;
using Grpc.Core;
using RabbitMQ.Client;

public sealed class TicketServiceImpl : TicketService.TicketServiceBase
{
    public override async Task<TicketReply> RequestTickets(TicketRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.UnitName) || request.TicketCount < 1)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Tên đơn vị hoặc số vé không hợp lệ."));

        var ticketId = Guid.NewGuid().ToString("N");
        var message = new TicketMessage(ticketId, request.UnitName.Trim(), request.TicketCount);
        var body = JsonSerializer.SerializeToUtf8Bytes(message);
        try
        {
            var factory = new ConnectionFactory { HostName = "localhost", RequestedConnectionTimeout = TimeSpan.FromSeconds(2) };
            await using var connection = await factory.CreateConnectionAsync(context.CancellationToken);
            var options = new CreateChannelOptions(publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true);
            await using var channel = await connection.CreateChannelAsync(options, context.CancellationToken);
            await channel.QueueDeclareAsync(TicketQueue.Name, durable: true, exclusive: false,
                autoDelete: false, arguments: null, cancellationToken: context.CancellationToken);
            var properties = new BasicProperties { ContentType = "application/json", Persistent = true };
            await channel.BasicPublishAsync(exchange: "", routingKey: TicketQueue.Name,
                mandatory: true, basicProperties: properties, body: body,
                cancellationToken: context.CancellationToken);
        }
        catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            throw new RpcException(new Status(StatusCode.Unavailable, "Không gửi được phiếu đến RabbitMQ."));
        }
        return new TicketReply { TicketId = ticketId };
    }
}

