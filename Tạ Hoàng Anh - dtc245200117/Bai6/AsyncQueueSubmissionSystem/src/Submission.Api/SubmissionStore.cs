using System.Collections.Concurrent;

namespace Submission.Api;

public sealed record SubmissionState(string Status, int? Score);

public sealed class SubmissionStore
{
    private readonly ConcurrentDictionary<int, SubmissionState> _submissions = new();
    private int _nextId = 1000;

    public int ReserveId() => Interlocked.Increment(ref _nextId);

    public void SetStatus(int submissionId, string status) =>
        _submissions[submissionId] = new SubmissionState(status, null);

    public bool TryGetState(int submissionId, out SubmissionState? state) =>
        _submissions.TryGetValue(submissionId, out state);

    public bool TryUpdateResult(int submissionId, string status, int score)
    {
        if (!_submissions.ContainsKey(submissionId))
        {
            return false;
        }

        _submissions[submissionId] = new SubmissionState(status, score);
        return true;
    }
}
