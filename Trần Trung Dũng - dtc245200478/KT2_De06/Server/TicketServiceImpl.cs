using System.Text.Json;
using Conference;
using Conference.Grpc;
using Grpc.Core;
using RabbitMQ.Client;

namespace Server;

public sealed class TicketServiceImpl(ILogger<TicketServiceImpl> logger)
    : TicketService.TicketServiceBase
{
    public override async Task<TicketReply> RequestTickets(TicketRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.Organization))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Tên đơn vị không được để trống."));
        if (request.TicketCount < 1)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Số vé phải từ 1 trở lên."));

        var message = new TicketMessage(Guid.NewGuid().ToString("N"),
            request.Organization.Trim(), request.TicketCount);
        byte[] body = JsonSerializer.SerializeToUtf8Bytes(message);
        var token = context.CancellationToken;

        try
        {
            var factory = new ConnectionFactory { HostName = "127.0.0.1" };
            await using var connection = await factory.CreateConnectionAsync(token);
            // Đợi RabbitMQ xác nhận đã nhận thông điệp trước khi trả mã phiếu.
            var options = new CreateChannelOptions(publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true);
            await using var channel = await connection.CreateChannelAsync(options, token);
            await TicketMessage.DeclareQueueAsync(channel, token);
            await channel.BasicPublishAsync(exchange: "", routingKey: TicketMessage.QueueName,
                mandatory: true, basicProperties: new BasicProperties
                {
                    ContentType = "application/json",
                    Persistent = true
                }, body: body, cancellationToken: token);
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogError(ex, "Lỗi gửi phiếu đến RabbitMQ");
            throw new RpcException(new Status(StatusCode.Unavailable, "Không thể gửi phiếu đến RabbitMQ."));
        }

        return new TicketReply { TicketId = message.TicketId };
    }
}
