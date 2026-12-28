using System.Text;
using System.Text.Json;
using Grpc.Core;
using RabbitMQ.Client;
using Ticketing;

public sealed class TicketServiceImpl : TicketService.TicketServiceBase
{
    private const string QueueName = "conference.tickets";

    public override async Task<TicketReply> RequestTickets(
        TicketRequest request,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.UnitName))
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "Tên đơn vị không được để trống hoặc chỉ chứa khoảng trắng."));
        }

        if (request.TicketCount < 1)
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "Số vé phải lớn hơn hoặc bằng 1."));
        }

        string maPhieu = $"TICKET-{Guid.NewGuid():N}".ToUpperInvariant();

        string jsonMessage = JsonSerializer.Serialize(new
        {
            ticketCode = maPhieu,
            unitName = request.UnitName,
            ticketCount = request.TicketCount
        });

        Console.WriteLine($"Thông điệp JSON: {jsonMessage}");

        var factory = new ConnectionFactory
        {
            HostName = "localhost"
        };

        await using var connection = await factory.CreateConnectionAsync();

        var channelOptions = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);

        await using var channel = await connection.CreateChannelAsync(channelOptions);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false);

        byte[] body = Encoding.UTF8.GetBytes(jsonMessage);

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: QueueName,
            mandatory: true,
            body: body);

        return new TicketReply
        {
            TicketCode = maPhieu
        };
    }
}
