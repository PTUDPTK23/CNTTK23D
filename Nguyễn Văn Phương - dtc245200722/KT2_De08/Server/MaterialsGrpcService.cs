using Grpc.Core;
using RabbitMQ.Client.Exceptions;
using Workshop.Contracts;

namespace Server;

// Ke thua lop co so duoc sinh ra tu materials.proto
public sealed class MaterialsGrpcService(MaterialsPublisher publisher, ILogger<MaterialsGrpcService> logger)
    : MaterialsService.MaterialsServiceBase
{
    public override async Task<IssueMaterialsReply> IssueMaterials(
        IssueMaterialsRequest request, ServerCallContext context)
    {
        // Kiem tra du lieu TRUOC khi gui thong diep: sai thi dung tai day, khong co gi vao hang doi
        if (string.IsNullOrWhiteSpace(request.ItemCode))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Ma mat hang khong duoc de trong."));
        if (request.Quantity < 1)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "So luong phai tu 1 tro len."));

        // Mot ma duy nhat: vua nam trong thong diep JSON, vua tra ve cho nguoi gui
        var ticket = new MaterialTicket(Guid.NewGuid().ToString(), request.ItemCode.Trim(), request.Quantity);

        try
        {
            // Cho gui xong moi di tiep. Client het han thi CancellationToken huy viec cho.
            await publisher.PublishAsync(ticket, context.CancellationToken);
        }
        catch (Exception ex) when (ex is BrokerUnreachableException or AlreadyClosedException
                                       or OperationInterruptedException or PublishException)
        {
            logger.LogError("Khong gui duoc phieu {TicketId}: {Error}", ticket.TicketId, ex.GetType().Name);
            throw new RpcException(new Status(StatusCode.Unavailable, "Khong gui duoc phieu toi RabbitMQ."));
        }

        logger.LogInformation("Da gui phieu {TicketId}: {ItemCode} x {Quantity}",
            ticket.TicketId, ticket.ItemCode, ticket.Quantity);
        return new IssueMaterialsReply { TicketId = ticket.TicketId };
    }
}
