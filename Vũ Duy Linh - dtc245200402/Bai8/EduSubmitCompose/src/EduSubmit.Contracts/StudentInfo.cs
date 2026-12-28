namespace EduSubmit.Contracts;

public static class StudentInfo
{
    // MSSV của sinh viên
    public const string Mssv = "dtc245200402";

    // Lấy 4 số cuối MSSV rồi nhân 100
    public static int SubmissionIdBase =>
        int.Parse(Mssv[^4..]) * 100;

    // Tiền tố hiển thị
    public static string Tag => $"[{Mssv}]";
}
