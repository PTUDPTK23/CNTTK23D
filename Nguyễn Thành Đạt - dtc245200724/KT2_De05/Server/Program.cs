using System.Text;
using System.Text.Json;
using Grpc.Core;
using MealOrders;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
    options.ListenLocalhost(5000, listen => listen.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2));
builder.Services.AddGrpc();
builder.Services.AddSingleton<RabbitOrderPublisher>();

var app = builder.Build();
app.MapGrpcService<MealOrderServiceImpl>();
app.MapGet("/", () => "Meal order gRPC service is running.");
app.Run();

public sealed class MealOrderServiceImpl(RabbitOrderPublisher publisher) : MealOrderService.MealOrderServiceBase
{
    public override async Task<OrderMealsReply> OrderMeals(OrderMealsRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.GroupName))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Tên đoàn không được để trống."));
        if (request.MealCount < 1)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Số suất ăn phải lớn hơn hoặc bằng 1."));

        var ticketId = Guid.NewGuid().ToString("N");
        var ticket = new MealTicket(ticketId, request.GroupName.Trim(), request.MealCount);
        await publisher.PublishAsync(ticket, context.CancellationToken);
        return new OrderMealsReply { TicketId = ticketId };
    }
}

public sealed record MealTicket(string TicketId, string GroupName, int MealCount);

public sealed class RabbitOrderPublisher : IAsyncDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IConnection? _connection;
    private IChannel? _channel;

    public async Task PublishAsync(MealTicket ticket, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_channel is null)
            {
                var factory = new ConnectionFactory { HostName = "localhost" };
                var connection = await factory.CreateConnectionAsync(cancellationToken);
                try
                {
                    var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
                    await channel.QueueDeclareAsync("kitchen.orders", durable: true, exclusive: false, autoDelete: false,
                        cancellationToken: cancellationToken);
                    _connection = connection;
                    _channel = channel;
                }
                catch
                {
                    await connection.DisposeAsync();
                    throw;
                }
            }

            var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(ticket));
            var properties = new BasicProperties { Persistent = true, ContentType = "application/json" };
            await _channel!.BasicPublishAsync("", "kitchen.orders", mandatory: true, properties, body, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _gate.WaitAsync();
        try
        {
            if (_channel is not null) await _channel.DisposeAsync();
            if (_connection is not null) await _connection.DisposeAsync();
        }
        finally
        {
            _gate.Release();
            _gate.Dispose();
        }
    }
}
