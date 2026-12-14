using System.Collections.Concurrent;
using System.Threading.Channels;
using EduSubmit.Grpc;

namespace Grading.GrpcService.Services;

public sealed class GradingHistoryStore
{
    private readonly object _gate = new();
    private readonly Dictionary<string, List<GradeRecord>> _history = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<Guid, Channel<GradeRecord>>> _watchers = new(StringComparer.OrdinalIgnoreCase);

    public GradeRecord Add(GradeRecord record)
    {
        lock (_gate)
        {
            if (!_history.TryGetValue(record.StudentId, out var records))
                _history[record.StudentId] = records = [];
            records.Add(record.Clone());
        }

        if (_watchers.TryGetValue(record.StudentId, out var watchers))
            foreach (var watcher in watchers.Values)
                watcher.Writer.TryWrite(record.Clone());
        return record;
    }

    public IReadOnlyList<GradeRecord> Get(string studentId)
    {
        lock (_gate)
            return _history.TryGetValue(studentId, out var records)
                ? records.Select(record => record.Clone()).ToArray()
                : [];
    }

    public (Guid Id, ChannelReader<GradeRecord> Reader) Subscribe(string studentId)
    {
        var id = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<GradeRecord>();
        _watchers.GetOrAdd(studentId, _ => new()).TryAdd(id, channel);
        return (id, channel.Reader);
    }

    public void Unsubscribe(string studentId, Guid id)
    {
        if (_watchers.TryGetValue(studentId, out var watchers))
        {
            if (watchers.TryRemove(id, out var channel)) channel.Writer.TryComplete();
            if (watchers.IsEmpty) _watchers.TryRemove(studentId, out _);
        }
    }
}
