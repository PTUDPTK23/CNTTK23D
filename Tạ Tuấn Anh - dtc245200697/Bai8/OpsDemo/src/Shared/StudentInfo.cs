// Thông tin cá nhân, dùng chung cho WebApi và BackendWorker (xem <Compile Include> trong .csproj).
// MSSV trong tệp .env phải khớp với hằng số ở đây.
public static class StudentInfo
{
    public const string Mssv = "dtc245200697";

    // 4 số cuối MSSV x 100: job đầu tiên là 69701.
    public static int IdBase => int.Parse(Mssv[^4..]) * 100;

    public static string Tag => $"[{Mssv}]";
}
