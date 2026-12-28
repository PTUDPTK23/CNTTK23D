namespace EduSubmit.Contracts;

public static class StudentInfo
{
    public const string Mssv = "dtc245200686";
    // 0686 x 100 = 68600 -> bài nộp đầu tiên là 68601
    public static int SubmissionIdBase => int.Parse(Mssv[^4..]) * 100;
    public static string Tag => $"[{Mssv}]";
}