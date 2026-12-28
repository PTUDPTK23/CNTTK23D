using ConferenceTickets;
using Grpc.Core;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using RabbitMQ.Client;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
    options.ConfigureEndpointDefaults(endpoint => endpoint.Protocols = HttpProtocols.Http2));
builder.Services.AddGrpc();
var app = builder.Build();
app.MapGrpcService<TicketServiceImpl>();
app.MapGet("/", () => "Conference ticket gRPC service is running.");
app.Run();

public sealed class TicketServiceImpl : TicketService.TicketServiceBase
{
    private const string QueueName = "conference.tickets";

    public override async Task<TicketReply> RequestTickets(TicketRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.OrganizationName) || request.TicketCount < 1)
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                "Organization name is required and ticket count must be greater than zero."));

        var ticketCode = $"CONF-{Guid.NewGuid():N}";
        var payload = JsonSerializer.SerializeToUtf8Bytes(new TicketMessage(
            ticketCode, request.OrganizationName.Trim(), request.TicketCount));

        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync(context.CancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: context.CancellationToken);
        await channel.QueueDeclareAsync(queue: QueueName, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: context.CancellationToken);
        await channel.BasicPublishAsync(exchange: "", routingKey: QueueName, mandatory: true,
            basicProperties: new BasicProperties { ContentType = "application/json" }, body: payload,
            cancellationToken: context.CancellationToken);

        return new TicketReply { TicketCode = ticketCode };
    }

    private sealed record TicketMessage(string TicketCode, string OrganizationName, int TicketCount);
}