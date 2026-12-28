using System.Text;
using System.Text.Json;
using Grpc.Core;
using Kitchen.Grpc;
using RabbitMQ.Client;

namespace Server.Services;

public record MealOrderMessage(string TicketId, string GroupName, int MealCount);

public class KitchenGrpcService : KitchenService.KitchenServiceBase
{
    private const string QueueName = "kitchen.orders";

    public override async Task<OrderMealsReply> OrderMeals(
        OrderMealsRequest request,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.GroupName))
        {
            throw new RpcException(
                new Status(StatusCode.InvalidArgument, "Tên đoàn không được để trống."));
        }

        if (request.MealCount < 1)
        {
            throw new RpcException(
                new Status(StatusCode.InvalidArgument, "Số suất ăn phải lớn hơn hoặc bằng 1."));
        }

        var ticketId = Guid.NewGuid().ToString();
        var orderMessage = new MealOrderMessage(
            ticketId,
            request.GroupName.Trim(),
            request.MealCount);

        var json = JsonSerializer.Serialize(orderMessage);
        var body = Encoding.UTF8.GetBytes(json);

        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: false,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: QueueName,
            body: body);

        Console.WriteLine($"[SERVER] Đã gửi phiếu {ticketId} - Đoàn: {orderMessage.GroupName} - Suất: {orderMessage.MealCount}");

        return new OrderMealsReply
        {
            TicketId = ticketId
        };
    }
}