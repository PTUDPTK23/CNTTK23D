using System.Collections.Concurrent;
using EduSubmit.Contracts;

namespace Submission.Api;

public sealed class SubmissionStore
{
    private readonly ConcurrentDictionary<int, SubmissionStatusResponse> _entries = new();
    private int _last = 1000;

    public int Create()
    {
        var id = Interlocked.Increment(ref _last);
        _entries[id] = new(id, "Processing");
        return id;
    }

    public void Remove(int id) => _entries.TryRemove(id, out _);
    public SubmissionStatusResponse? Get(int id) => _entries.GetValueOrDefault(id);

    public bool Finish(int id, GradeResult result)
    {
        if (!_entries.TryGetValue(id, out var current)) return false;
        // First completed result wins, even when a delivery is repeated.
        if (current.Status == "Processing")
            _entries.TryUpdate(id, new(id, "Graded", result.Score, result.GradedBy), current);
        return true;
    }
}
