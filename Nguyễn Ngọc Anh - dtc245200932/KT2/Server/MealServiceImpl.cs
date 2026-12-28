using System.Text;
using System.Text.Json;
using Grpc.Core;
using MealSystem;
using RabbitMQ.Client;

public class MealServiceImpl : MealService.MealServiceBase
{
    private const string QueueName = "kitchen.orders";

    public override async Task<OrderMealsReply> OrderMeals(OrderMealsRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.GroupName) || request.MealCount < 1)
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "Ten doan khong duoc trong va so suat an phai lon hon hoac bang 1."));
        }

        string ticketId = $"PH-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";
        var orderData = new
        {
            TicketId = ticketId,
            GroupName = request.GroupName.Trim(),
            MealCount = request.MealCount
        };
        string json = JsonSerializer.Serialize(orderData);
        byte[] body = Encoding.UTF8.GetBytes(json);

        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        var props = new BasicProperties { Persistent = true };

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: QueueName,
            mandatory: false,
            basicProperties: props,
            body: body);

        return new OrderMealsReply { TicketId = ticketId };
    }
}
