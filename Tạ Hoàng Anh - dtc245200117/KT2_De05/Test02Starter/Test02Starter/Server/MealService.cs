using System.Text.Json;
using Grpc.Core;
using Kitchen.Contracts;
using RabbitMQ.Client;

namespace Kitchen.Server;

public sealed class MealService : Kitchen.Contracts.MealService.MealServiceBase
{
    public override async Task<OrderMealsReply> OrderMeals(
        OrderMealsRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.GroupName) || request.MealCount < 1)
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                "Ten doan khong duoc trong va so suat an phai lon hon hoac bang 1."));

        var ticketId = Guid.NewGuid().ToString("N");
        var order = new KitchenOrder(ticketId, request.GroupName.Trim(), request.MealCount);
        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync(context.CancellationToken);
        
        // Publisher confirms: wait for RabbitMQ before replying.
        var options = new CreateChannelOptions(
            publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true);
        await using var channel = await connection.CreateChannelAsync(options, context.CancellationToken);
        await channel.QueueDeclareAsync("kitchen.orders", durable: true,
            exclusive: false, autoDelete: false, arguments: null,
            cancellationToken: context.CancellationToken);
        var properties = new BasicProperties { Persistent = true, ContentType = "application/json" };
        await channel.BasicPublishAsync(exchange: "", routingKey: "kitchen.orders",
            mandatory: true, basicProperties: properties,
            body: JsonSerializer.SerializeToUtf8Bytes(order),
            cancellationToken: context.CancellationToken);
        return new OrderMealsReply { TicketId = ticketId };
    }
}
