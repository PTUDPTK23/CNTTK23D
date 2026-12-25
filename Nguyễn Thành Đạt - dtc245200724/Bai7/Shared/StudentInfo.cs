namespace Bai7.Common;

public static class StudentInfo
{
    public const string DefaultMssv = "dtc245200724";
    public static string Mssv { get; } = ReadMssv();
    public static string Last4 => Mssv[^4..];
    public static int SubmissionIdBase => int.Parse(Last4, System.Globalization.CultureInfo.InvariantCulture) * 100;
    public static string Tag => $"[{Mssv}]";

    private static string ReadMssv()
    {
        var value = Environment.GetEnvironmentVariable("BAI7_MSSV") ?? DefaultMssv;
        if (value.Length < 4 || !value[^4..].All(char.IsAsciiDigit))
            throw new InvalidOperationException("BAI7_MSSV phai ket thuc bang 4 chu so.");
        return value.ToLowerInvariant();
    }
}
