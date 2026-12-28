public static class StudentInfo
{
    public const string Mssv = "dtc245200478";
    public const string Tag = "[" + Mssv + "]";
    public static int JobBase => int.Parse(Mssv[^4..]) * 100;
}
