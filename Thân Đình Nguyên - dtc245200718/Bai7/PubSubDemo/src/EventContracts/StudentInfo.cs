namespace EventContracts;

public static class StudentInfo
{
    public const string Mssv = "dtc245200718";

    // Lấy 4 chữ số cuối MSSV
    public static string Last4 => Mssv[^4..];

    // Tiền tố in đầu mỗi dòng log
    public static string Tag => $"[{Mssv}]";
}