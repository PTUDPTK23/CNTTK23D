using System.Text.Json;
using Grpc.Core;
using RabbitMQ.Client;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Test02.Meals;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddGrpc();
builder.Services.AddSingleton(new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost"
});

builder.WebHost.ConfigureKestrel(options => options.ListenLocalhost(5107, listen => listen.Protocols = HttpProtocols.Http2));

var app = builder.Build();
app.MapGrpcService<MealOrderService>();
app.MapGet("/", () => "Meal order gRPC server is running.");
app.Run();

sealed class MealOrderService(ConnectionFactory factory) : MealOrdering.MealOrderingBase
{
    private const string QueueName = "kitchen.orders";

    public override async Task<OrderMealsReply> OrderMeals(OrderMealsRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.GroupName))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Ten doan khong duoc de trong."));
        if (request.MealCount < 1)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "So suat an phai >= 1."));

        var ticketId = $"MEAL-{Guid.NewGuid():N}"[..17].ToUpperInvariant();
        var payload = JsonSerializer.SerializeToUtf8Bytes(new MealOrderMessage(ticketId, request.GroupName.Trim(), request.MealCount));

        await using var connection = await factory.CreateConnectionAsync(context.CancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: context.CancellationToken);
        await channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false,
            arguments: null, cancellationToken: context.CancellationToken);
        await channel.BasicPublishAsync(exchange: "", routingKey: QueueName, body: payload,
            cancellationToken: context.CancellationToken);

        Console.WriteLine($"Da gui phieu {ticketId} vao {QueueName}.");
        return new OrderMealsReply { TicketId = ticketId };
    }
}

sealed record MealOrderMessage(string TicketId, string GroupName, int MealCount);



