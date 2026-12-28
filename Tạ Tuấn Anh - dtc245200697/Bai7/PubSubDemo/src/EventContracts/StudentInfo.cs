// Thông tin cá nhân: MSSV hiện ở mọi dòng log, mã sự kiện và tên kết nối.
namespace EventContracts;

public static class StudentInfo
{
    public const string Mssv = "dtc245200697";

    // 4 chữ số cuối MSSV, làm tiền tố mã sự kiện: EVT-0697-a1b2c3
    public static string Last4 => Mssv[^4..];

    // Tiền tố đầu mỗi dòng log
    public static string Tag => $"[{Mssv}]";
}
