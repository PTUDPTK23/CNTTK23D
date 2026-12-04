var assignments = new List<Assignment>
{
    new(
        Id: 1,
        Title: "Bai tap REST API",
        Description: "Xay dung API quan ly bai tap va luot nop.",
        DueDate: new DateOnly(2026, 3, 15),
        IsOpen: true,
        MaxPoints: 10,
        Submissions: [new("SV001", "received"), new("SV002", "graded")]),
    new(
        Id: 2,
        Title: "Bai tap SignalR",
        Description: "Theo doi trang thai nop bai bang SignalR.",
        DueDate: new DateOnly(2026, 3, 22),
        IsOpen: true,
        MaxPoints: 10,
        Submissions: [new("SV001", "processing")]),
    new(
        Id: 3,
        Title: "Bai tap GraphQL",
        Description: "Xay dung truy van GraphQL cho EduSubmit.",
        DueDate: new DateOnly(2026, 3, 29),
        IsOpen: false,
        MaxPoints: 20,
        Submissions: [])
};

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.Run();

sealed record Assignment(
    int Id,
    string Title,
    string Description,
    DateOnly DueDate,
    bool IsOpen,
    int MaxPoints,
    List<Submission> Submissions);

sealed record Submission(string StudentCode, string Status);
