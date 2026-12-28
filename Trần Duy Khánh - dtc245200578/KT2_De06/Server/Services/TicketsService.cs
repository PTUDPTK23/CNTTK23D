
using ConferenceTickets;
using Grpc.Core;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace Server.Services;

public class TicketsService : TicketService.TicketServiceBase
{
    public override async Task<TicketReply> RequestTickets(
        TicketRequest request,
        ServerCallContext context)
    {
        // Tam thoi de test deadline cau 9

        // Cau 4: Kiem tra du lieu
        if (string.IsNullOrWhiteSpace(request.UnitName))
        {
            throw new RpcException(
                new Status(
                    StatusCode.InvalidArgument,
                    "Ten don vi khong duoc de trong"));
        }

        if (request.TicketCount < 1)
        {
            throw new RpcException(
                new Status(
                    StatusCode.InvalidArgument,
                    "So ve phai lon hon hoac bang 1"));
        }

        // Cau 5: Sinh ma phieu va tao JSON
        string ticketId = Guid.NewGuid().ToString("N");

        var ticket = new
        {
            TicketId = ticketId,
            UnitName = request.UnitName,
            TicketCount = request.TicketCount
        };

        string json = JsonSerializer.Serialize(ticket);

        // Cau 6: Gui JSON vao RabbitMQ
        var factory = new ConnectionFactory
        {
            HostName = "localhost"
        };

        await using var connection =
            await factory.CreateConnectionAsync();

        await using var channel =
            await connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(
            queue: "conference.tickets",
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        byte[] body = Encoding.UTF8.GetBytes(json);

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: "conference.tickets",
            body: body);

        Console.WriteLine($"Da gui RabbitMQ: {json}");

        return new TicketReply
        {
            TicketId = ticketId
        };
    }
}
