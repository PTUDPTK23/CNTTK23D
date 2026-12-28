using System.Text.Json;
using Grpc.Core;
using MealOrder.Grpc;
using RabbitMQ.Client;

namespace Server.Services;

public record MealTicket(string TicketId, string GroupName, int MealCount);

public class MealOrderingService : MealOrdering.MealOrderingBase
{
    private const string QueueName = "kitchen.orders";

    public override async Task<OrderMealsReply> OrderMeals(
        OrderMealsRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.GroupName) || request.MealCount < 1)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                "Ten doan khong duoc trong va so suat an phai tu 1 tro len."));
        }

        var ticket = new MealTicket(
            Guid.NewGuid().ToString(), request.GroupName, request.MealCount);
        var body = JsonSerializer.SerializeToUtf8Bytes(ticket);

        var ct = context.CancellationToken;
        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync(ct);
        var options = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);
        await using var channel = await connection.CreateChannelAsync(options, ct);

        await channel.QueueDeclareAsync(queue: QueueName, durable: true,
            exclusive: false, autoDelete: false, arguments: null,
            cancellationToken: ct);
        await channel.BasicPublishAsync(exchange: "", routingKey: QueueName,
            body: body, cancellationToken: ct);

        return new OrderMealsReply { TicketId = ticket.TicketId };
    }
}




