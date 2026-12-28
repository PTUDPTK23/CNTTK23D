using System.Text.Json;
using Grpc.Core;
using MealOrdering;
using RabbitMQ.Client;

sealed class MealOrderingGrpcService : MealOrderingService.MealOrderingServiceBase
{
    private const string QueueName = "kitchen.orders";

    public override async Task<OrderMealsReply> OrderMeals(
        OrderMealsRequest request,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.GroupName) || request.MealCount < 1)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                "Tên đoàn phải có nội dung và số suất ăn phải lớn hơn 0."));
        }

        var ticketId = Guid.NewGuid().ToString("N");
        var ticket = new MealTicket(ticketId, request.GroupName, request.MealCount);
        var body = JsonSerializer.SerializeToUtf8Bytes(ticket);

        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync(context.CancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: context.CancellationToken);
        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: false,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: context.CancellationToken);
        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: QueueName,
            body: body,
            cancellationToken: context.CancellationToken);

        return new OrderMealsReply { TicketId = ticketId };
    }
}

sealed record MealTicket(string TicketId, string GroupName, int MealCount);
