namespace EventContracts;

public static class StudentInfo
{
    public const string Mssv = "dtc245200478";
    public static string Tag => $"[{Mssv}]";
    public static string Last4 => Mssv[^4..];
    public static string NextId() => $"EVT-{Last4}-{Guid.NewGuid().ToString("N")[..6]}";
}
