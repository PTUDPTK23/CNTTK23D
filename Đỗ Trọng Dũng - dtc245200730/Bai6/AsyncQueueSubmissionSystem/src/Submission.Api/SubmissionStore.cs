using System.Collections.Concurrent;

namespace Submission.Api;

public sealed class SubmissionStore
{
    private readonly ConcurrentDictionary<int, string> _submissions = new();
    private int _lastId = 1000;

    public int NextId() => Interlocked.Increment(ref _lastId);

    public string MarkProcessing(int id)
    {
        const string processing = "Processing";
        _submissions[id] = processing;
        return processing;
    }

    public string? GetStatus(int id) => _submissions.GetValueOrDefault(id);
}
