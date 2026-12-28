sealed record Assignment(
    int Id, string Title, string Description, DateOnly DueDate, bool IsOpen, int MaxPoints,
    IReadOnlyList<Submission> Submissions)
{
    public static IReadOnlyList<Assignment> SampleData { get; } =
    [
        new(1, "Bai tap REST API", "Xay dung API quan ly bai tap va luot nop.",
            new(2026, 3, 15), true, 100, [new("SV001", "received"), new("SV002", "graded")]),
        new(2, "Bai tap SignalR", "Gui thong bao thay doi trang thai theo thoi gian thuc.",
            new(2026, 3, 22), true, 80, [new("SV001", "processing")]),
        new(3, "Bai tap GraphQL", "Chon truong phu hop voi nhu cau cua may khach.",
            new(2026, 3, 29), false, 100, [])
    ];
}

sealed record Submission(string StudentCode, string Status);
