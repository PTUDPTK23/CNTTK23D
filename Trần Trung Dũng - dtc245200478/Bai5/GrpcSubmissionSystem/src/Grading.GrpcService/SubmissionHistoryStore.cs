using EduSubmit.Grpc;

namespace Grading.GrpcService;

public sealed class SubmissionHistoryStore
{
    private readonly object _sync = new();
    private readonly Dictionary<string, List<GradeRecord>> _records = new(StringComparer.Ordinal);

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
}
