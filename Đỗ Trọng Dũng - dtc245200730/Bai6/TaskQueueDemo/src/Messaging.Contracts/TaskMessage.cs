namespace Messaging.Contracts;

// Ten hang doi la DIEM HEN cua hai ben: go sai ten khong bao loi (khai bao = tao moi),
// nen dat thanh hang so de trinh bien dich bat loi go sai.
public static class QueueNames
{
    public const string TaskQueue = "demo.task.queue";
}

// Thong diep tren day: ben gui tuan tu hoa thanh JSON, ben nhan doc lai cung kieu nay
public sealed record TaskMessage(
    string TaskId,
    string TaskName,
    int Priority,
    DateTimeOffset CreatedAt);
