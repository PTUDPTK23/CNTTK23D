namespace Shared;
public static class StudentInfo
{
    public const string Mssv = "dtc245200714";
    public static string Tag => $"[{Mssv}]";
}
public record JobRequest(string Text);
public record JobResult(string JobId, int TaskNumber, string Text);
