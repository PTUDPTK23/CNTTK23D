
namespace EventContracts;

public static class StudentInfo
{
    public const string Mssv = "dtc245200578";

    // Lấy 4 ký tự cuối MSSV
    public static string Last4 => Mssv[^4..];

    // Tiền tố hiển thị trên log
    public static string Tag => $"[{Mssv}]";
}
