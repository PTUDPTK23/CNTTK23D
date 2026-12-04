using System.Text.Json.Serialization;

sealed record Assignment(int Id, string Title, string Description, DateOnly DueDate,
    bool IsOpen, List<Submission> Submissions, int MaxPoints);
sealed record Submission(string StudentCode, string Status);
sealed record GraphqlRequest(string? Query);
sealed record GraphqlResponse(Dictionary<string, object?>? Data, string[]? Errors)
{
    [JsonIgnore] public bool HasErrors => Errors is { Length: > 0 };
    public static GraphqlResponse FromData(Dictionary<string, object?> data) => new(data, null);
    public static GraphqlResponse FromError(string message) => new(null, [message]);
}

static class EduData
{
    public static List<Assignment> Create() =>
    [
        new(Id: 1, Title: "Bai tap REST API",
            Description: "Xay dung API quan ly bai tap va luot nop.",
            DueDate: new DateOnly(2026, 3, 15), IsOpen: true,
            Submissions: [new("SV001", "received"), new("SV002", "graded")], MaxPoints: 10),
        new(Id: 2, Title: "Bai tap SignalR",
            Description: "Theo doi trang thai luot nop theo thoi gian thuc.",
            DueDate: new DateOnly(2026, 3, 22), IsOpen: true,
            Submissions: [new("SV001", "processing")], MaxPoints: 10),
        new(Id: 3, Title: "Bai tap GraphQL",
            Description: "Truy van du lieu bai tap theo truong can hien thi.",
            DueDate: new DateOnly(2026, 3, 29), IsOpen: false,
            Submissions: [], MaxPoints: 10)
    ];
}
