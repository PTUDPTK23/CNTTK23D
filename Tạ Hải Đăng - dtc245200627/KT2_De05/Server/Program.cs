using System.Text;
using Grpc.Core;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using RabbitMQ.Client;
using Test02.Contracts;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
    options.ListenLocalhost(5000, listenOptions => listenOptions.Protocols = HttpProtocols.Http2));
var rabbitPublisher = await RabbitPublisher.CreateAsync();
builder.Services.AddSingleton(rabbitPublisher);
builder.Services.AddGrpc();
var app = builder.Build();
app.MapGrpcService<OrderServiceImpl>();
app.MapGet("/", () => "OrderMeals gRPC server. Use a gRPC client.");
app.Run();

public sealed class OrderServiceImpl(RabbitPublisher publisher) : OrderService.OrderServiceBase
{
    public override async Task<OrderMealsReply> OrderMeals(OrderMealsRequest request, ServerCallContext context)
    {
        var teamName = request.TeamName?.Trim() ?? string.Empty;
        if (teamName.Length == 0 || request.Meals <= 0)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Tên đội không được trống và số suất ăn phải lớn hơn 0."));

        var id = Guid.NewGuid().ToString("N");
        var payload = System.Text.Json.JsonSerializer.Serialize(new MealOrder(id, teamName, request.Meals));
        await publisher.PublishAsync(payload, context.CancellationToken);
        return new OrderMealsReply { Accepted = true, Message = $"Đã nhận phiếu {id}." };
    }
}

public sealed class RabbitPublisher : IAsyncDisposable
{
    private readonly IConnection _connection;
    private readonly IChannel _channel;
    private RabbitPublisher(IConnection connection, IChannel channel) { _connection = connection; _channel = channel; }

    public static async Task<RabbitPublisher> CreateAsync()
    {
        var factory = new ConnectionFactory { HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost" };
        var connection = await factory.CreateConnectionAsync();
        var channel = await connection.CreateChannelAsync();
        await channel.ExchangeDeclareAsync("meal.orders", ExchangeType.Direct, durable: true);
        await channel.QueueDeclareAsync("kitchen.orders", durable: true, exclusive: false, autoDelete: false);
        await channel.QueueBindAsync("kitchen.orders", "meal.orders", "meal.order");
        return new RabbitPublisher(connection, channel);
    }

    public async Task PublishAsync(string json, CancellationToken cancellationToken)
    {
        var body = Encoding.UTF8.GetBytes(json);
        var properties = new BasicProperties { ContentType = "application/json", DeliveryMode = DeliveryModes.Persistent };
        await _channel.BasicPublishAsync("meal.orders", "meal.order", mandatory: true, basicProperties: properties, body: body, cancellationToken: cancellationToken);
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();
}

public sealed record MealOrder(string Id, string TeamName, int Meals);
