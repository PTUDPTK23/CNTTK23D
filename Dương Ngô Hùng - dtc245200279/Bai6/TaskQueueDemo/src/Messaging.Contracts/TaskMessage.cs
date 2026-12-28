namespace Messaging.Contracts;

// Ma nguon 6.3: mot hang so ten hang doi, mot record thong diep, hai ben cung tham chieu.
public static class QueueNames
{
    public const string TaskQueue = "demo.task.queue";
}

public sealed record TaskMessage(
    string TaskId,
    string TaskName,
    int Priority,
    DateTimeOffset CreatedAt);
