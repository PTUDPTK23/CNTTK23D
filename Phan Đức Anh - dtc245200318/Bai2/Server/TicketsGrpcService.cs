using System.Text.Json;
using Grpc.Core;
using RabbitMQ.Client;
using Test02Starter.Contracts;

public sealed class TicketsGrpcService : TicketService.TicketServiceBase
{
    private const string QueueName = "conference.tickets";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public override async Task<TicketReply> RequestTickets(
        TicketRequest request,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.OrganizationName))
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "Tên đơn vị không được để trống."));
        }

        if (request.TicketCount < 1)
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "Số vé phải lớn hơn 0."));
        }

        var ticketId = $"TKT-{Guid.NewGuid():N}".ToUpperInvariant();
        var envelope = new TicketEnvelope
        {
            TicketId = ticketId,
            OrganizationName = request.OrganizationName.Trim(),
            TicketCount = request.TicketCount
        };
        var body = JsonSerializer.SerializeToUtf8Bytes(envelope, JsonOptions);

        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync(context.CancellationToken);
        await using var channel = await connection.CreateChannelAsync(
            cancellationToken: context.CancellationToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: context.CancellationToken);

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: QueueName,
            body: body,
            cancellationToken: context.CancellationToken);

        return new TicketReply { TicketId = ticketId };
    }
}
