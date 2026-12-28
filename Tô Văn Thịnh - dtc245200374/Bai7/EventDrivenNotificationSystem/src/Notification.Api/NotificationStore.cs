using System.Collections.Concurrent;
using EduSubmit.Contracts;

public sealed class NotificationStore
{
    private readonly ConcurrentDictionary<int, SubmissionNotification> _items = new();

    public void Save(SubmissionGradedEvent gradedEvent)
    {
        var notification = new SubmissionNotification(
            gradedEvent.SubmissionId,
            gradedEvent.StudentId,
            gradedEvent.Score,
            gradedEvent.Status,
            gradedEvent.GradedAt);

        _items[notification.SubmissionId] = notification;
    }

    public bool TryGet(int submissionId, out SubmissionNotification? notification) =>
        _items.TryGetValue(submissionId, out notification);
}
