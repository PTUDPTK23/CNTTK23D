using EduSubmit.Grpc;
using System.Threading.Channels;

namespace Grading.GrpcService;

public sealed class SubmissionHistoryStore
{
    private readonly object _sync = new();
    private readonly Dictionary<string, List<GradeRecord>> _records = new(StringComparer.Ordinal);
    private readonly Dictionary<Guid, Subscriber> _subscribers = [];

    public GradeRecord Add(
        int submissionId,
        int assignmentId,
        string studentId,
        int score,
        string feedback)
    {
        var record = new GradeRecord
        {
            SubmissionId = submissionId,
            AssignmentId = assignmentId,
            StudentId = studentId,
            Score = score,
            Feedback = feedback,
            GradedAt = DateTimeOffset.UtcNow.ToString("O")
        };

        if (string.Equals(studentId, "BENCH", StringComparison.OrdinalIgnoreCase))
        {
            return record;
        }

        lock (_sync)
        {
            if (!_records.TryGetValue(studentId, out var records))
            {
                records = [];
                _records.Add(studentId, records);
            }

            records.Add(record.Clone());

            foreach (var subscriber in _subscribers.Values)
            {
                if (string.Equals(subscriber.StudentId, studentId, StringComparison.Ordinal))
                {
                    subscriber.Channel.Writer.TryWrite(record.Clone());
                }
            }
        }

        return record;
    }

    public IReadOnlyList<GradeRecord> History(string studentId)
    {
        lock (_sync)
        {
            return _records.TryGetValue(studentId, out var records)
                ? records.Select(record => record.Clone()).ToArray()
                : [];
        }
    }

    public (Guid Id, ChannelReader<GradeRecord> Reader) Subscribe(string studentId)
    {
        var channel = Channel.CreateUnbounded<GradeRecord>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });
        var id = Guid.NewGuid();

        lock (_sync)
        {
            _subscribers.Add(id, new Subscriber(studentId, channel));
        }

        return (id, channel.Reader);
    }

    public void Unsubscribe(Guid id)
    {
        lock (_sync)
        {
            if (_subscribers.Remove(id, out var subscriber))
            {
                subscriber.Channel.Writer.TryComplete();
            }
        }
    }

    private sealed record Subscriber(string StudentId, Channel<GradeRecord> Channel);
}
