using Grpc.Core;
using Meals.Contracts;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

public class MealServiceImpl : MealService.MealServiceBase
{
    public override async Task<OrderMealsReply> OrderMeals(
        OrderMealsRequest request,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.GroupName))
        {
            throw new RpcException(
                new Status(StatusCode.InvalidArgument,
                    "Tên đoàn không được để trống."));
        }

        if (request.MealCount < 1)
        {
            throw new RpcException(
                new Status(StatusCode.InvalidArgument,
                    "Số suất ăn phải từ 1 trở lên."));
        }

        var ticketId = Guid.NewGuid().ToString("N");

        var order = new
        {
            TicketId = ticketId,
            GroupName = request.GroupName,
            MealCount = request.MealCount
        };

        var json = JsonSerializer.Serialize(order);
        var body = Encoding.UTF8.GetBytes(json);

        var factory = new ConnectionFactory
        {
            HostName = "localhost"
        };

        await using var connection =
            await factory.CreateConnectionAsync();

        await using var channel =
            await connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(
            queue: "kitchen.orders",
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        var properties = new BasicProperties
        {
            ContentType = "application/json",
            Persistent = true
        };

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: "kitchen.orders",
            mandatory: true,
            basicProperties: properties,
            body: body);

        return new OrderMealsReply
        {
            TicketId = ticketId
        };
    }
}