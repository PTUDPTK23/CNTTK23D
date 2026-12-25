// Thông tin cá nhân: MSSV hiện ở mọi dòng log, mã bài nộp và tên kết nối.
// Mã bài nộp bắt đầu từ <4 số cuối MSSV> x 100 + 1: 69701, 69702, ...
namespace EduSubmit.Contracts;

public static class StudentInfo
{
    public const string Mssv = "dtc245200697";

    public static int SubmissionIdBase => int.Parse(Mssv[^4..]) * 100;

    public static string Tag => $"[{Mssv}]";
}
