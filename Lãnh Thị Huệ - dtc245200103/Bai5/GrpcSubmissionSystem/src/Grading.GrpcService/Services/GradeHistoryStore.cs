using System.Collections.Concurrent;
using System.Threading.Channels;
using EduSubmit.Grpc;

namespace Grading.GrpcService.Services;

public sealed class GradeHistoryStore
{
    private readonly ConcurrentQueue<GradeRecord> _records = new();
    private readonly ConcurrentDictionary<Guid, Subscriber> _subscribers = new();

    public void Add(GradeRecord record)
    {
        _records.Enqueue(record.Clone());
        foreach (var subscriber in _subscribers.Values)
        {
            if (string.Equals(subscriber.StudentId, record.StudentId, StringComparison.OrdinalIgnoreCase))
            {
                subscriber.Channel.Writer.TryWrite(record.Clone());
            }
        }
    }

    public IReadOnlyList<GradeRecord> ForStudent(string studentId) =>
        _records
            .Where(record => string.Equals(record.StudentId, studentId, StringComparison.OrdinalIgnoreCase))
            .Select(record => record.Clone())
            .ToArray();

    public (Guid Id, ChannelReader<GradeRecord> Reader) Subscribe(string studentId)
    {
        var id = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<GradeRecord>(new UnboundedChannelOptions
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

    private sealed record Subscriber(string StudentId, Channel<GradeRecord> Channel);
}
