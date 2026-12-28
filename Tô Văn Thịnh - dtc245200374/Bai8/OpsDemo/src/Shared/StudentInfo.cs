public static class StudentInfo
{
    public const string Mssv = "dtc245200374";
    public static string Tag => $"[{Mssv}]";
    public static int IdBase => int.Parse(Mssv[^4..]) * 100;
}
