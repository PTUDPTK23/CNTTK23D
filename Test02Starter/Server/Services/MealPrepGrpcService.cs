using System.Text;
using System.Text.Json;
using Grpc.Core;
using MealPrep.Contracts;
using RabbitMQ.Client;

namespace Server.Services;

public class MealPrepGrpcService : MealPrepService.MealPrepServiceBase
{
    private const string QueueName = "kitchen.orders";

    public override async Task<OrderMealsReply> OrderMeals(OrderMealsRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.TeamName))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Ten doan khong duoc de trong hoac chi chua khoang trang."));

        if (request.MealCount < 1)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "So suat an phai lon hon hoac bang 1."));

        string ticketCode = $"MEAL-{Guid.NewGuid().ToString("N")[..8].ToUpper()}";
        var payload = new
        {
            TicketCode = ticketCode,
            TeamName = request.TeamName.Trim(),
            MealCount = request.MealCount
        };
        byte[] body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload));

        // Kết nối RabbitMQ, khai báo queue kitchen.orders và gửi qua default exchange
        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: QueueName,
            body: body);

        // Chỉ trả phản hồi sau khi thao tác gửi hoàn tất
        return new OrderMealsReply { TicketCode = ticketCode };
    }
}