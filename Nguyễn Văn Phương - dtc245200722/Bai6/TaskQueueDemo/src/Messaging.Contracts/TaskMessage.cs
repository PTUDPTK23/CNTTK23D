namespace Messaging.Contracts;

// Hop dong dung chung: ten hang doi la hang so de trinh bien dich bat loi go sai
public static class QueueNames
{
    public const string TaskQueue = "demo.task.queue";
}

// Thong diep di tren day (JSON). Priority dung cho phan luyen tap PI 6.2.
public sealed record TaskMessage(
    string TaskId,
    string TaskName,
    int Priority,
    DateTimeOffset CreatedAt);
