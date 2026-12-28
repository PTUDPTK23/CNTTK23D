namespace EduSubmit.Contracts;

// ===== THONG TIN CA NHAN SINH VIEN BAT BUOC SUA TRUOC KHI CHAY =====
// Doi "dtc245200123" thanh MSSV cua em (chu thuong) va sua .env cho khop.
public static class StudentInfo
{
    public const string Mssv = "dtc245200502";
    public static int IdBase => int.Parse(Mssv[^4..]) * 100;
    public static string Tag => $"[{Mssv}]";
}
