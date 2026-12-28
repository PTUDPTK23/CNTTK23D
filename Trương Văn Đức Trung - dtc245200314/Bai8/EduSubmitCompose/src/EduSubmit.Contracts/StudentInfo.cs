namespace EduSubmit.Contracts;

public static class StudentInfo
{
    public const string Mssv = "dtc245200314";
    public static string Last4 => Mssv[^4..];
    public static int SubmissionIdBase => int.Parse(Last4) * 100;
    public static string Tag => $"[{Mssv}]";
    public static void Log(string text) =>
        Console.WriteLine($"{Tag} {DateTime.Now:HH:mm:ss} {text}");
}
