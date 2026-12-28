using System.Text;
using System.Text.Json;
using Grpc.Core;
using RabbitMQ.Client;

namespace Meals;

public class MealService : MealOrdering.MealOrderingBase
{
    public override async Task<OrderMealsReply> OrderMeals(OrderMealsRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.GroupName) || request.MealCount < 1)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Tên đoàn và số suất ăn không hợp lệ."));

        var ticket = new MealTicket(Guid.NewGuid().ToString("N"), request.GroupName, request.MealCount);
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(ticket));
        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true));
        await channel.QueueDeclareAsync(queue: Kitchen.Queue, durable: true, exclusive: false, autoDelete: false);
        var properties = new BasicProperties { ContentType = "application/json", Persistent = true };
        await channel.BasicPublishAsync(exchange: "", routingKey: Kitchen.Queue, mandatory: true,
            basicProperties: properties, body: body);

        return new OrderMealsReply { TicketCode = ticket.TicketCode };
    }
}
