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
        Submissions:
        [
            new Submission("SV001", "received"),
            new Submission("SV002", "graded")
        ]
    ),
    new(
        Id: 2,
        Title: "Bai tap SignalR",
        Description: "Xay dung chuc nang thong bao trang thai thoi gian thuc.",
        DueDate: new DateOnly(2026, 3, 20),
        IsOpen: true,
        Submissions:
        [
            new Submission("SV001", "processing")
        ]
    ),
    new(
        Id: 3,
        Title: "Bai tap GraphQL",
        Description: "Xay dung API truy van du lieu bang GraphQL.",
        DueDate: new DateOnly(2026, 3, 25),
        IsOpen: false,
        Submissions: []
    )
};
var executor = new SimpleGraphqlExecutor(assignments);
app.MapGet("/", () => Results.Ok(new
{
    service = "EduSubmit GraphQL API",
    endpoint = "/graphql",
    method = "POST"
}));
app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = executor.Execute(request.Query);

    return response.HasErrors
        ? Results.BadRequest(response)
        : Results.Ok(response);
});
app.MapGet("/api/assignments", () =>
{
    var result = assignments.Select(a => new
    {
        a.Id,
        a.Title,
        a.Description,
        a.DueDate,
        a.IsOpen,
        a.Submissions
    });

    return Results.Ok(new { assignments = result });
});
app.Run();