using System.Threading.Channels;
using EduSubmit.Grpc;
using Grpc.Core;

sealed class GradeStore
{
    private readonly object gate = new();
    private readonly Dictionary<string, List<GradeRecord>> history = new(StringComparer.Ordinal);
    private readonly Dictionary<Guid, (string Student, Channel<GradeRecord> Channel)> watchers = new();

    public void Add(GradeRecord record)
    {
        lock (gate)
        {
            if (!history.TryGetValue(record.StudentId, out var records))
                history[record.StudentId] = records = [];
            records.Add(record);

            foreach (var watcher in watchers.Values)
            {
                if (watcher.Student == record.StudentId && !watcher.Channel.Writer.TryWrite(record))
                    watcher.Channel.Writer.TryComplete(new RpcException(
                        new Status(StatusCode.ResourceExhausted, "Doc luong qua cham. Hay goi GetSubmissionHistory.")));
            }
        }
    }

    public GradeRecord[] History(string student)
    {
        lock (gate)
            return history.TryGetValue(student, out var records) ? records.ToArray() : [];
    }

    public (Guid Id, ChannelReader<GradeRecord> Reader) Subscribe(string student)
    {
        var id = Guid.NewGuid();
        var channel = Channel.CreateBounded<GradeRecord>(new BoundedChannelOptions(64)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true
        });
        lock (gate)
            watchers.Add(id, (student, channel));
        return (id, channel.Reader);
    }

    public void Unsubscribe(Guid id)
    {
        lock (gate)
        {
            if (watchers.Remove(id, out var watcher))
                watcher.Channel.Writer.TryComplete();
        }
    }
}
