using System.Collections.Concurrent;

namespace Submission.Api;

public sealed class SubmissionStore
{
    private readonly ConcurrentDictionary<int, string> _statuses = new();
    private int _nextId = 1000;

    public int ReserveId() => Interlocked.Increment(ref _nextId);

    public void SetStatus(int submissionId, string status) => _statuses[submissionId] = status;

    public bool TryGetStatus(int submissionId, out string? status) =>
        _statuses.TryGetValue(submissionId, out status);
}
