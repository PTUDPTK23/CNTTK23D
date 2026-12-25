// ===== THÔNG TIN CÁ NHÂN – SINH VIÊN =====

namespace EventContracts;

public static class StudentInfo
{
    // Mã sinh viên
    public const string Mssv = "dtc245200402";

    // Lấy 4 ký tự cuối MSSV
    public static string Last4 => Mssv[^4..];

    // Tiền tố hiển thị trong Console
    public static string Tag => $"[{Mssv}]";
}