// MSSV dùng chung cho WebApi và BackendWorker (xem <Compile Include=...> trong .csproj).
// PHẢI giống MSSV trong tệp .env cạnh compose.yaml.
public static class StudentInfo
{
    public const string Mssv = "dtc245200279";

    // Mã job bắt đầu từ <4 số cuối MSSV> x 100 + 1 -> 27901, 27902, ...
    public static int IdBase => int.Parse(Mssv[^4..]) * 100;

    public static string Tag => $"[{Mssv}]";
}
