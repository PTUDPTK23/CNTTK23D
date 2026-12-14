using System.Collections.Concurrent;
using System.Threading.Channels;
using EduSubmit.Grpc;

namespace Grading.GrpcService.Services;

public sealed class NotificationHub
{
    private readonly ConcurrentDictionary<Guid, Subscriber> _subscribers = new();

    public void Publish(Notification notification)
    {
        foreach (var subscriber in _subscribers.Values)
        {
            if (string.Equals(subscriber.StudentId, notification.StudentId, StringComparison.OrdinalIgnoreCase))
            {
                subscriber.Channel.Writer.TryWrite(notification.Clone());
            }
        }
    }

    public (Guid Id, ChannelReader<Notification> Reader) Subscribe(string studentId)
    {
        var id = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<Notification>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });
        _subscribers[id] = new Subscriber(studentId, channel);
        return (id, channel.Reader);
    }

    public void Unsubscribe(Guid id)
    {
        if (_subscribers.TryRemove(id, out var subscriber))
        {
            subscriber.Channel.Writer.TryComplete();
        }
    }

    private sealed record Subscriber(string StudentId, Channel<Notification> Channel);
}
