// ===== THONG TIN CA NHAN SINH VIEN BAT BUOC SUA TRUOC KHI CHAY =====
// Doi "dtc245200123" thanh MSSV cua em (chu thuong). Sua xong, sua luon MSSV trong tep .env
// (cung thu muc voi compose.yaml) cho khop.
// Tu MSSV, chuong trinh sinh ra:
//   - ma job bat dau tu <4 so cuoi MSSV> x 100 + 1 (VD: ...0123 -> 12301, 12302, ...)
//   - tien to [MSSV] o dau moi dong log
//   - truong "student" trong moi phan hoi JSON
// Tep nay duoc dung chung cho WebApi va BackendWorker (xem <Compile Include=...> trong .csproj).
public static class StudentInfo
{
    public const string Mssv = "dtc245200502";
    public static int IdBase => int.Parse(Mssv[^4..]) * 100;
    public static string Tag => $"[{Mssv}]";
}
