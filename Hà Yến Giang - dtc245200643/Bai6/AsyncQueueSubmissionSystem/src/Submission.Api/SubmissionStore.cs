
using System.Collections.Concurrent;
using System.Threading;

public sealed class SubmissionStore
{
    private readonly ConcurrentDictionary<int, string> _submissions = new();

    private int _nextId = 0;

    public int CreateProcessingSubmission()
    {
        var id = Interlocked.Increment(ref _nextId);

        _submissions[id] = "Processing";

        return id;
    }

    public string? GetStatus(int submissionId)
    {
        return _submissions.TryGetValue(submissionId, out var status)
            ? status
            : null;
    }
}
