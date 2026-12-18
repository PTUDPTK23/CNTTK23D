
using System.Collections.Concurrent;

namespace Submission.Api;

public sealed class SubmissionStore
{
    private readonly ConcurrentDictionary<int, string> _statuses = new();

    // Giá trị khởi tạo 1000 để ID đầu tiên là 1001,
    // khớp ví dụ minh họa trong slide.
    // PDF không quy định giá trị bắt đầu của ID.
    private int _nextId = 1000;

    public int CreateProcessingSubmission()
    {
        var submissionId = Interlocked.Increment(ref _nextId);

        _statuses[submissionId] = "Processing";

        return submissionId;
    }

    public string? GetStatus(int submissionId)
    {
        return _statuses.TryGetValue(submissionId, out var status)
            ? status
            : null;
    }
}
