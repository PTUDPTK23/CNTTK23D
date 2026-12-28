using System.Text.Json;
using Conference.Contracts;
using Conference.Messaging;
using Grpc.Core;
using RabbitMQ.Client;

public sealed class TicketServiceImpl : TicketService.TicketServiceBase
{
    public override async Task<TicketReply> RequestTickets(TicketRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.OrganizationName))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                "Tên đơn vị không được để trống hoặc chỉ chứa khoảng trắng."));
        }

        if (request.TicketCount < 1)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                "Số vé phải lớn hơn hoặc bằng 1."));
        }

        string code = Guid.NewGuid().ToString("N");
        var message = new TicketMessage(code, request.OrganizationName, request.TicketCount);
        byte[] body = JsonSerializer.SerializeToUtf8Bytes(message);

        var factory = BrokerSettings.CreateFactory();
        await using var connection = await factory.CreateConnectionAsync(context.CancellationToken);
        var options = new CreateChannelOptions(
            publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true);
        await using var channel = await connection.CreateChannelAsync(options, context.CancellationToken);
        await channel.QueueDeclareAsync(queue: TicketMessage.QueueName, durable: true,
            exclusive: false, autoDelete: false, arguments: null, cancellationToken: context.CancellationToken);

        var properties = new BasicProperties { ContentType = "application/json", Persistent = true };
        await channel.BasicPublishAsync(exchange: "", routingKey: TicketMessage.QueueName,
            mandatory: true, basicProperties: properties, body: body, cancellationToken: context.CancellationToken);

        return new TicketReply { TicketCode = code };
    }
}
