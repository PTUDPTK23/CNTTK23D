using System.Text.Json;
using Conference;
using Grpc.Core;
using RabbitMQ.Client;

public class TicketingService : Ticketing.TicketingBase
{
    private const string QueueName = "conference.tickets";

    public override async Task<TicketReply> RequestTickets(TicketRequest request, ServerCallContext context)
    {
        // Câu 4: kiểm tra dữ liệu trước khi gửi thông điệp
        if (string.IsNullOrWhiteSpace(request.Organization) || request.Quantity < 1)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                "Tên đơn vị không được trống và số vé phải từ 1 trở lên."));
        }

        // Câu 5: một mã phiếu dùng chung cho thông điệp và phản hồi
        var ticketCode = Guid.NewGuid().ToString("N");
        var body = JsonSerializer.SerializeToUtf8Bytes(new
        {
            TicketCode = ticketCode,
            request.Organization,
            request.Quantity
        });

        // Câu 6: khai báo hàng đợi và gửi qua default exchange
        var cancellationToken = context.CancellationToken;
        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync(cancellationToken);

        // Bật publisher confirms: BasicPublishAsync chỉ hoàn tất khi broker đã nhận
        var options = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);
        await using var channel = await connection.CreateChannelAsync(options, cancellationToken);

        await channel.QueueDeclareAsync(queue: QueueName, durable: true, exclusive: false,
            autoDelete: false, arguments: null, cancellationToken: cancellationToken);

        await channel.BasicPublishAsync(exchange: "", routingKey: QueueName, body: body,
            cancellationToken: cancellationToken);

        return new TicketReply { TicketCode = ticketCode };
    }
}
