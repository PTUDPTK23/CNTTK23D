using System.Text.Json;
using ConferenceTickets;
using Grpc.Core;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
    options.ListenLocalhost(5001, listen => listen.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2));
builder.Services.AddGrpc();
builder.Services.AddSingleton<TicketPublisher>();

var app = builder.Build();
app.MapGrpcService<TicketGrpcService>();
app.MapGet("/", () => "Conference ticket gRPC service is running.");
app.Run();

public sealed class TicketGrpcService(TicketPublisher publisher) : TicketService.TicketServiceBase
{
    public override async Task<TicketReply> RequestTickets(TicketRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.OrganizationName))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Tên đơn vị không được để trống."));
        if (request.TicketCount < 1)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Số vé phải lớn hơn hoặc bằng 1."));

        var ticketId = $"CONF-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}";
        var ticket = new TicketMessage(ticketId, request.OrganizationName.Trim(), request.TicketCount);
        await publisher.PublishAsync(ticket, context.CancellationToken);
        return new TicketReply { TicketId = ticketId };
    }
}

public sealed record TicketMessage(string TicketId, string OrganizationName, int TicketCount);

public sealed class TicketPublisher
{
    private const string QueueName = "conference.tickets";
    private readonly ConnectionFactory _factory = new() { HostName = "localhost" };

    public async Task PublishAsync(TicketMessage ticket, CancellationToken cancellationToken)
    {
        await using var connection = await _factory.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false,
            arguments: null, cancellationToken: cancellationToken);

        var body = JsonSerializer.SerializeToUtf8Bytes(ticket);
        var properties = new BasicProperties { Persistent = true, ContentType = "application/json" };
        await channel.BasicPublishAsync(exchange: "", routingKey: QueueName, mandatory: true,
            basicProperties: properties, body: body, cancellationToken: cancellationToken);
    }
}
