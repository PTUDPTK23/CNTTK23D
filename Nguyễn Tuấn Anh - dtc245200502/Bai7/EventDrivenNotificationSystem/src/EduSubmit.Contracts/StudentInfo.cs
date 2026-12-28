// ===== THONG TIN CA NHAN SINH VIEN =====
// Ma bai nop bat dau tu <4 so cuoi MSSV> x 100 + 1 (MSSV ...0502 -> 50201, 50202, ...)
namespace EduSubmit.Contracts;

public static class StudentInfo
{
    public const string Mssv = "dtc245200502";
    public static int SubmissionIdBase => int.Parse(Mssv[^4..]) * 100;
    public static string Tag => $"[{Mssv}]";
}
