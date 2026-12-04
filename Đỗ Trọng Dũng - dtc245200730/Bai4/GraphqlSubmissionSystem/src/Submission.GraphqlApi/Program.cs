var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Du lieu mau: 3 bai tap trong bo nho (thay cho CSDL). Doi so co ten (Id: 1, ...) de doc khi record nhieu tham so.
var assignments = new List<Assignment>
{
    new(Id: 1, Title: "Bai tap REST API",
        Description: "Xay dung API quan ly bai tap va luot nop.",
        DueDate: new DateOnly(2026, 3, 15), IsOpen: true, MaxPoints: 10,
        Submissions: [new Submission("SV001", "received"),
                      new Submission("SV002", "graded")]),
    new(Id: 2, Title: "Bai tap SignalR",
        Description: "Day trang thai luot nop theo thoi gian thuc.",
        DueDate: new DateOnly(2026, 4, 5), IsOpen: true, MaxPoints: 10,
        Submissions: [new Submission("SV001", "processing")]),
    new(Id: 3, Title: "Bai tap GraphQL",
        Description: "Diem cuoi GraphQL cho danh sach bai tap.",
        DueDate: new DateOnly(2026, 4, 26), IsOpen: false, MaxPoints: 5,
        Submissions: [])
};

app.Logger.LogInformation("Da nap {Count} bai tap, {Submissions} luot nop vao bo nho.",
    assignments.Count, assignments.Sum(a => a.Submissions.Count));

// Executor tao mot lan, dung lai cho moi yeu cau
var executor = new SimpleGraphqlExecutor(assignments);

app.MapGet("/", () => Results.Ok(new
{
    service = "EduSubmitGraphqlApi",
    graphqlEndpoint = "/graphql",
    restEndpoint = "/api/assignments"
}));

// REST kieu Bai 2 de so sanh: may chu quyet dinh hinh dang, tra du moi truong (ke ca mang submissions)
app.MapGet("/api/assignments", () => Results.Ok(assignments));

// Mot diem vao duy nhat cho moi truy van GraphQL
app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = executor.Execute(request.Query);
    return response.HasErrors
        ? Results.BadRequest(response)
        : Results.Ok(response);
});

app.Run();

// Assignment co nhieu Submission (quan he 1-n). BT1: them MaxPoints (diem toi da)
record Assignment(int Id, string Title, string Description, DateOnly DueDate,
    bool IsOpen, int MaxPoints, List<Submission> Submissions);

// Status la chuoi: received / processing / graded nhu Bai 3
record Submission(string StudentCode, string Status);
