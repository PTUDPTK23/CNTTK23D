using EduSubmit.Grpc;

namespace Grading.GrpcService.Services;

public sealed class GradingHistoryStore
{
    private readonly object _sync = new();
    private readonly List<GradeRecord> _records = [];

    public void Add(GradeRecord record)
    {
        lock (_sync)
        {
            _records.Add(record);
        }
    }

    public IReadOnlyList<GradeRecord> History(string studentId)
    {
        lock (_sync)
        {
            return _records
                .Where(r => string.Equals(r.StudentId, studentId, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
    }
}
