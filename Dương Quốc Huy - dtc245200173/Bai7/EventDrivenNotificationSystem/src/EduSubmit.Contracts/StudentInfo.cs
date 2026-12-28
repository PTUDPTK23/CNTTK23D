namespace EduSubmit.Contracts;

public static class StudentInfo
{
    public const string Mssv = "dtc245200173";
    public static string Last4 => Mssv[^4..];
    public static string Tag => $"[{Mssv}]";
    public static int SubmissionIdBase => int.Parse(Last4) * 100;
}
