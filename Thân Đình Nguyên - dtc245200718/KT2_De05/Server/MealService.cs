using System.Text.Json;
using Grpc.Core;
using MealOrders;
using RabbitMQ.Client;

public class MealService : MealOrdering.MealOrderingBase
{
    public override async Task<OrderMealsReply> OrderMeals(
        OrderMealsRequest request,
        ServerCallContext context)
    {
        // Cau 4: Kiem tra du lieu
        if (string.IsNullOrWhiteSpace(request.GroupName)
            || request.MealCount < 1)
        {
            throw new RpcException(
                new Status(
                    StatusCode.InvalidArgument,
                    "Ten doan khong duoc rong va so suat phai >= 1"
                )
            );
        }

        // Cau 5: Tao ma phieu
        string ticketId = Guid.NewGuid().ToString("N");

        var ticket = new
        {
            ticketId,
            groupName = request.GroupName,
            mealCount = request.MealCount
        };

        byte[] body = JsonSerializer.SerializeToUtf8Bytes(ticket);

        // Cau 6: Gui phieu vao RabbitMQ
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
            durable: false,
            exclusive: false,
            autoDelete: false,
            arguments: null
        );

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: "kitchen.orders",
            mandatory: false,
            body: body
        );

        Console.WriteLine($"Da gui phieu: {ticketId}");

        return new OrderMealsReply
        {
            TicketId = ticketId
        };
    }
}
