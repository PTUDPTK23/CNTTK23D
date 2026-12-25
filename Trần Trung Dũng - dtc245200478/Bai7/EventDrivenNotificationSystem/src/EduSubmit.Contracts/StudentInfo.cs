namespace EduSubmit.Contracts;

public static class StudentInfo
{
    public const string Mssv = "dtc245200478";
    public static int SubmissionIdBase => int.Parse(Mssv[^4..]) * 100;
    public static string Tag => $"[{Mssv}]";
    public static void Log(string text) => Console.WriteLine($"{Tag} {DateTime.Now:HH:mm:ss} {text}");
}
