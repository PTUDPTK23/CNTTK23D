using System.Collections.Concurrent;
using System.Threading.Channels;
using EduSubmit.Grpc;
using Grpc.Core;

sealed class SubmissionHistory
{
    private readonly ConcurrentDictionary<string, StudentHistory> students = new(StringComparer.Ordinal);

    public void Add(GradeRecord record)
    {
        var student = GetStudent(record.StudentId);
        lock (student)
        {
            student.Records.Add(record);
            foreach (var updates in student.Subscribers)
            {
                if (!updates.Writer.TryWrite(record))
                {
                    updates.Writer.TryComplete(new RpcException(new Status(StatusCode.ResourceExhausted,
                        "Doc luong qua cham. Co the doc lai lich su qua GetSubmissionHistory.")));
                }
            }
        }
    }

    public GradeRecord[] Read(string studentId)
    {
        if (!students.TryGetValue(studentId, out var student))
            return [];

        lock (student)
            return student.Records.ToArray();
    }

    public Channel<GradeRecord> Subscribe(string studentId)
    {
        var student = GetStudent(studentId);
        var updates = Channel.CreateBounded<GradeRecord>(new BoundedChannelOptions(32) { SingleReader = true });
        lock (student)
            student.Subscribers.Add(updates);
        return updates;
    }

    public void Unsubscribe(string studentId, Channel<GradeRecord> updates)
    {
        var student = students[studentId];
        lock (student)
            student.Subscribers.Remove(updates);
        updates.Writer.TryComplete();
    }

    private StudentHistory GetStudent(string studentId) => students.GetOrAdd(studentId, static _ => new StudentHistory());

    private sealed class StudentHistory
    {
        public List<GradeRecord> Records { get; } = [];
        public List<Channel<GradeRecord>> Subscribers { get; } = [];
    }
}
