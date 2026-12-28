namespace Shared;
public static class StudentInfo
{
    public const string Mssv = "dtc245200318";
    public static int IdBase => int.Parse(Mssv[^4..]) * 100;
    public static string Tag => "[" + Mssv + "]";
}
public sealed record BackendWork(string Student, string Backend, int ProcessId, long Calls, int TasksReceived, int TasksProcessed);
public sealed record CreateJobRequest(string Title);
public sealed record BackendTask(int JobId, string Title, string Student);
public sealed record TaskResult(int TaskNo, int JobId, string Title, string Backend, bool Done);
public sealed record FaultRequest(string Mode, int Count = 1, int DelayMs = 3000);
