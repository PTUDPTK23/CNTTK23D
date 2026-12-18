using System.Collections.Concurrent;
using System.Threading;

namespace Submission.Api;

public sealed class SubmissionStore
{
    private readonly ConcurrentDictionary<int, string> _statuses = new();
    private int _nextId = 1000;

    public int CreateProcessingSubmission()
    {
        var id = Interlocked.Increment(ref _nextId);
        _statuses[id] = "Processing";
        return id;
    }

    public void SetStatus(int id, string status) => _statuses[id] = status;

    public string? GetStatus(int id) => _statuses.TryGetValue(id, out var status) ? status : null;
}
