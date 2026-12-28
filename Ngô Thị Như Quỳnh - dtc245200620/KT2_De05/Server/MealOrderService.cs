using System.Text.Json;
using Grpc.Core;
using Kitchen.Grpc;
using Kitchen.Messaging;
using RabbitMQ.Client;

namespace Kitchen.Server;

public sealed class MealOrderService : KitchenService.KitchenServiceBase
{
    public override async Task<OrderMealsReply> OrderMeals(OrderMealsRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.GroupName) || request.MealCount < 1)
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument, "Tên đoàn phải có nội dung và số suất ăn phải từ 1 trở lên."));
        }

        var ticketCode = Guid.NewGuid().ToString("N");
        var order = new MealOrder(ticketCode, request.GroupName, request.MealCount);
        var body = JsonSerializer.SerializeToUtf8Bytes(order);
        var token = context.CancellationToken;

        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync(token);
        var options = new CreateChannelOptions(
            publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true);
        await using var channel = await connection.CreateChannelAsync(options, token);

        await channel.QueueDeclareAsync(MealOrder.QueueName, durable: true, exclusive: false,
            autoDelete: false, cancellationToken: token);
        var properties = new BasicProperties { ContentType = "application/json", Persistent = true };
        await channel.BasicPublishAsync("", MealOrder.QueueName, mandatory: true,
            basicProperties: properties, body: body, cancellationToken: token);

        return new OrderMealsReply { TicketCode = ticketCode };
    }
}
