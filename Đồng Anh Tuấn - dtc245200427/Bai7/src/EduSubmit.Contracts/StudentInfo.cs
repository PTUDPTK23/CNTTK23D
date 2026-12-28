namespace EduSubmit.Contracts;

public static class StudentInfo
{
    public const string Mssv = "dtc245200427";
    public static string Tag => $"[{Mssv}]";
    public static int SubmissionIdBase => int.Parse(Mssv[^4..]) * 100 + 1;
}
