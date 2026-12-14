using System.Threading.Channels;
using EduSubmit.Grpc;

namespace Grading.GrpcService;

public sealed class GradeStore
{
    private readonly object gate = new();
    private readonly List<GradeRecord> records = new();
    private readonly Dictionary<Guid, (string StudentId, Channel<GradeRecord> Channel)> subscriptions = new();

    public void Add(GradeRecord record)
    {
        lock (gate)
        {
            records.Add(record);
            foreach (var subscription in subscriptions.Values)
            {
                if (subscription.StudentId == record.StudentId)
                    subscription.Channel.Writer.TryWrite(record);
            }
        }
    }

    public GradeRecord[] History(string studentId)
    {
        lock (gate)
            return records.Where(record => record.StudentId == studentId).ToArray();
    }

    public (Guid Id, ChannelReader<GradeRecord> Reader) Subscribe(string studentId)
    {
        var id = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<GradeRecord>();
        lock (gate)
            subscriptions.Add(id, (studentId, channel));

        return (id, channel.Reader);
    }

    public void Unsubscribe(Guid id)
    {
        lock (gate)
        {
            if (subscriptions.Remove(id, out var subscription))
                subscription.Channel.Writer.TryComplete();
        }
    }
}
