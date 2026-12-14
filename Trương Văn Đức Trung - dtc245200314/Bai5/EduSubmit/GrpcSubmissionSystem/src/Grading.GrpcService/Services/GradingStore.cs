using EduSubmit.Grpc;

namespace Grading.GrpcService.Services;

public sealed class GradingStore
{
    private readonly object _gate = new();
    private readonly Dictionary<string, List<GradeRecord>> _records = new(StringComparer.OrdinalIgnoreCase);
    private int _lastSubmissionId = 1000;

    public GradeRecord Add(GradeSubmissionRequest request, int score, string feedback)
    {
        lock (_gate)
        {
            var id = request.SubmissionId > 0 ? request.SubmissionId : ++_lastSubmissionId;
            _lastSubmissionId = Math.Max(_lastSubmissionId, id);
            var record = new GradeRecord
            {
                SubmissionId = id,
                AssignmentId = request.AssignmentId,
                StudentId = request.StudentId,
                Score = score,
                Feedback = feedback,
                GradedAt = DateTimeOffset.UtcNow.ToString("O")
            };
            if (!_records.TryGetValue(record.StudentId, out var studentRecords))
                _records[record.StudentId] = studentRecords = [];
            studentRecords.Add(record.Clone());
            return record;
        }
    }

    public IReadOnlyList<GradeRecord> GetHistory(string studentId)
    {
        lock (_gate)
            return _records.TryGetValue(studentId, out var records)
                ? records.Select(record => record.Clone()).ToArray()
                : Array.Empty<GradeRecord>();
    }
}
