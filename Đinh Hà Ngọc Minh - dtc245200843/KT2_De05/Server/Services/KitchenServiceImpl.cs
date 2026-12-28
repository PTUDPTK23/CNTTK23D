using System.Text;
using System.Text.Json;
using Grpc.Core;
using Kitchen.Contracts;
using RabbitMQ.Client;

namespace Server.Services;

public class KitchenServiceImpl : KitchenService.KitchenServiceBase
{
    private const string QueueName = "kitchen.orders";

    public override async Task<OrderMealsReply> OrderMeals(
        OrderMealsRequest request,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.GroupName))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Tên đoàn không được để trống."));
        }

        if (request.MealCount < 1)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Số suất ăn phải lớn hơn hoặc bằng 1."));
        }

        var ticketId = $"KT-{Guid.NewGuid():N}"[..11].ToUpperInvariant();
        var payload = new
        {
            TicketId = ticketId,
            GroupName = request.GroupName.Trim(),
            MealCount = request.MealCount
        };
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload));

        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync(context.CancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: context.CancellationToken);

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

        return new OrderMealsReply { TicketId = ticketId };
    }
}
