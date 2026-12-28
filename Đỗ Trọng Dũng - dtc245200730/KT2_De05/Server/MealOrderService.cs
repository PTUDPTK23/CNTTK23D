using System.Text.Json;
using Grpc.Core;
using Meals;
using RabbitMQ.Client;

public class MealOrderService(IConnection connection) : MealService.MealServiceBase
{
    private const string QueueName = "kitchen.orders";

    public override async Task<OrderMealsReply> OrderMeals(OrderMealsRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.GroupName))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "ten doan ko duoc de trong"));
        if (request.Quantity < 1)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "so suat an phai tu 1 tro len"));

        var ticketId = Guid.NewGuid().ToString();
        var body = JsonSerializer.SerializeToUtf8Bytes(new
        {
            TicketId = ticketId,
            GroupName = request.GroupName,
            Quantity = request.Quantity
        });

        var options = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);
        await using var channel = await connection.CreateChannelAsync(options, context.CancellationToken);

        await channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: context.CancellationToken);

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: QueueName,
            mandatory: true,
            basicProperties: new BasicProperties { Persistent = true, ContentType = "application/json" },
            body: body,
            cancellationToken: context.CancellationToken);

        return new OrderMealsReply { TicketId = ticketId };
    }
}
