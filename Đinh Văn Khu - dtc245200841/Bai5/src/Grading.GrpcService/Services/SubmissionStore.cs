using System.Collections.Concurrent;
using System.Threading.Channels;
using EduSubmit.Grpc;

namespace Grading.GrpcService.Services;

public sealed class SubmissionStore
{
    private readonly ConcurrentDictionary<string, List<GradeRecord>> _history = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<Guid, (string StudentId, Channel<GradeRecord> Channel)> _watchers = new();

    public void Add(GradeRecord record)
    {
        var records = _history.GetOrAdd(record.StudentId, _ => []);
        lock (records)
            records.Add(record.Clone());

        foreach (var watcher in _watchers.Values)
        {
            if (string.Equals(watcher.StudentId, record.StudentId, StringComparison.OrdinalIgnoreCase))
                watcher.Channel.Writer.TryWrite(record.Clone());
        }
    }

    public IReadOnlyList<GradeRecord> History(string studentId)
    {
        if (!_history.TryGetValue(studentId, out var records))
            return [];
        lock (records)
            return records.Select(record => record.Clone()).ToArray();
    }

    public (Guid Id, ChannelReader<GradeRecord> Reader) Subscribe(string studentId)
    {
        var channel = Channel.CreateUnbounded<GradeRecord>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });
        var id = Guid.NewGuid();
        _watchers[id] = (studentId, channel);
        return (id, channel.Reader);
    }

    public void Unsubscribe(Guid id)
    {
        if (_watchers.TryRemove(id, out var watcher))
            watcher.Channel.Writer.TryComplete();
    }
}
