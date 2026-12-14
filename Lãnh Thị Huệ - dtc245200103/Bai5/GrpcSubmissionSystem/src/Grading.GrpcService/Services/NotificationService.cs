using EduSubmit.Grpc;
using Grpc.Core;

namespace Grading.GrpcService.Services;

public sealed class NotificationService : EduSubmit.Grpc.NotificationService.NotificationServiceBase
{
    private readonly NotificationHub _hub;
    private readonly ILogger<NotificationService> _logger;
    private int _lastId;

    public NotificationService(NotificationHub hub, ILogger<NotificationService> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public override Task<SendNotificationReply> SendNotification(
        SendNotificationRequest request,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.StudentId) || string.IsNullOrWhiteSpace(request.Message) ||
            (int)request.Kind is < 1 or > 3)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                "student_id, message và notification kind hợp lệ là bắt buộc."));
        }

        var notification = new EduSubmit.Grpc.Notification
        {
            NotificationId = Interlocked.Increment(ref _lastId),
            StudentId = request.StudentId,
            Kind = request.Kind,
            Message = request.Message,
            CreatedAtUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };
        _hub.Publish(notification);
        _logger.LogInformation("[Notification] gửi {Kind} cho {StudentId}", request.Kind, request.StudentId);
        return Task.FromResult(new SendNotificationReply
        {
            NotificationId = notification.NotificationId,
            Accepted = true
        });
    }

    public override async Task WatchNotifications(
        WatchNotificationsRequest request,
        IServerStreamWriter<EduSubmit.Grpc.Notification> responseStream,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.StudentId))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Thiếu student_id."));
        }

        var (id, reader) = _hub.Subscribe(request.StudentId);
        try
        {
            await foreach (var item in reader.ReadAllAsync(context.CancellationToken))
            {
                await responseStream.WriteAsync(item);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("WatchNotifications canceled for {StudentId}", request.StudentId);
        }
        finally
        {
            _hub.Unsubscribe(id);
        }
    }
}
