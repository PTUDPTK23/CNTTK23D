namespace EventContracts;

public static class StudentInfo
{
    public const string Mssv = "dtc245200686";
    // 4 chữ số cuối MSSV: EVT-0686-a1b2c3
    public static string Last4 => Mssv[^4..];
    public static string Tag => $"[{Mssv}]";
}