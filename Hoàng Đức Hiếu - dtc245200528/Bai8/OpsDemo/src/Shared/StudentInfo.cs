// Tệp dùng chung cho WebApi và BackendWorker (xem <Compile Include=...> trong .csproj).
// MSSV ở đây phải giống MSSV trong tệp .env.
public static class StudentInfo
{
    public const string Mssv = "dtc245200528";

    // 4 số cuối MSSV x 100: mã job bắt đầu từ 52801
    public static int IdBase => int.Parse(Mssv[^4..]) * 100;

    public static string Tag => $"[{Mssv}]";
}
