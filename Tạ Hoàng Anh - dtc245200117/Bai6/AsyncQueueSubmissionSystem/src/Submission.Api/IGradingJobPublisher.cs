using EduSubmit.Contracts;

namespace Submission.Api;

public interface IGradingJobPublisher
{
    Task PublishAsync(GradingJobMessage message, CancellationToken cancellationToken = default);
}
