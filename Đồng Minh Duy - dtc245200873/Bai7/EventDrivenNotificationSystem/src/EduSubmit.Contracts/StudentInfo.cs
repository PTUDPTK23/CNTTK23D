namespace EduSubmit.Contracts;

public static class StudentInfo
{
    public const string Mssv = "dtc245200873";
    public static string Last4 => Mssv[^4..];
    public static int SubmissionIdBase => int.Parse(Last4) * 100;
    public static string Tag => $"[{Mssv}]";
}
