using System.Collections.Concurrent;
using EduSubmit.Contracts;

namespace Submission.Api;

public sealed class SubmissionStore
{
    private readonly ConcurrentDictionary<int, SubmissionStatus> _submissions = new();
    private int _nextId = 1000;

    public SubmissionStatus AddQueued(GradingJobMessage job)
    {
        var status = new SubmissionStatus(
            job.SubmissionId,
            job.AssignmentId,
            job.StudentId,
            job.Priority,
            "Queued",
            job.SubmittedAt);

        _submissions[job.SubmissionId] = status;
        return status;
    }

    public int NextId() => Interlocked.Increment(ref _nextId);

    public SubmissionStatus? Find(int submissionId) =>
        _submissions.TryGetValue(submissionId, out var status) ? status : null;

    public void Remove(int submissionId) => _submissions.TryRemove(submissionId, out _);

    public SubmissionStatus? MarkGraded(int submissionId, GradeResultRequest result)
    {
        while (_submissions.TryGetValue(submissionId, out var current))
        {
            var updated = current with
            {
                Status = "Graded",
                Score = result.Score,
                GradedBy = result.GradedBy,
                GradedAt = result.GradedAt
            };

            if (_submissions.TryUpdate(submissionId, updated, current))
            {
                return updated;
            }
        }

        return null;
    }
}
