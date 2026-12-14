using System.Collections.Concurrent;
using EduSubmit.Grpc;

public sealed class GradingStore
{
    private readonly ConcurrentQueue<GradeRecord> _records = new();

    public void Add(GradeRecord record) => _records.Enqueue(record);

    public GradeRecord[] GetForStudent(string studentId) =>
        _records
            .Where(record => string.Equals(record.StudentId, studentId, StringComparison.Ordinal))
            .OrderBy(record => record.SubmissionId)
            .Select(record => record.Clone())
            .ToArray();
}
