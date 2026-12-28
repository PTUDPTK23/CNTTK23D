// ===== THÔNG TIN CÁ NHÂN =====
// Mã bài nộp bắt đầu từ <4 số cuối MSSV> x 100 + 1   (MSSV ...0722 -> 72201, 72202, ...)
namespace EduSubmit.Contracts;

public static class StudentInfo
{
    public const string Mssv = "dtc245200722";

    public static int SubmissionIdBase => int.Parse(Mssv[^4..]) * 100;

    public static string Tag => $"[{Mssv}]";
}
