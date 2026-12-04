var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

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
        Description: "Thong bao trang thai luot nop theo thoi gian thuc.",
        DueDate: new DateOnly(2026, 3, 22),
        IsOpen: true,
        MaxPoints: 15,
        Submissions: [new("SV001", "processing")]),
    new(
        Id: 3,
        Title: "Bai tap GraphQL",
        Description: "Truy van danh sach bai tap theo cac truong duoc chon.",
        DueDate: new DateOnly(2026, 3, 29),
        IsOpen: false,
        MaxPoints: 20,
        Submissions: [])
};

var executor = new SimpleGraphqlExecutor(
    assignments,
    app.Configuration.GetValue<bool>("Graphql:NestedSelections"));

app.MapGet("/", () => Results.Ok(new
{
    service = "SubmissionGraphqlApi",
    graphqlEndpoint = "/graphql"
}));

app.MapGet("/api/assignments", () => Results.Ok(assignments));

app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = executor.Execute(request.Query);
    return response.HasErrors ? Results.BadRequest(response) : Results.Ok(response);
});

app.Run();

internal sealed record Assignment(
    int Id,
    string Title,
    string Description,
    DateOnly DueDate,
    bool IsOpen,
    int MaxPoints,
    List<Submission> Submissions);

internal sealed record Submission(string StudentCode, string Status);
internal sealed record GraphqlRequest(string? Query);
