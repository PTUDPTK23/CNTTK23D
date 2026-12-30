// ===== THÔNG TIN CÁ NHÂN =====
// Dùng chung cho WebApi và BackendWorker (xem <Compile Include=...> trong hai tệp .csproj).
// MSSV ở đây phải giống MSSV trong tệp .env cạnh compose.yaml.
// Mã job bắt đầu từ <4 số cuối MSSV> x 100 + 1   (MSSV ...0722 -> 72201, 72202, ...)
public static class StudentInfo
{
    public const string Mssv = "dtc245200722";

    public static int IdBase => int.Parse(Mssv[^4..]) * 100;

    public static string Tag => $"[{Mssv}]";
}
