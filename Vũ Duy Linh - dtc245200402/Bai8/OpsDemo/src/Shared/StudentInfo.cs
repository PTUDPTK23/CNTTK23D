// ===== THONG TIN CA NHAN SINH VIEN =====
// MSSV: dtc245200402 (khop voi tep .env cung thu muc compose.yaml)
// Ma job bat dau tu <4 so cuoi MSSV> x 100 + 1 -> 40201, 40202, ...
public static class StudentInfo
{
    public const string Mssv = "dtc245200402";
    public static int IdBase => int.Parse(Mssv[^4..]) * 100;
    public static string Tag => $"[{Mssv}]";
}
