var builder = WebApplication.CreateBuilder(args);

var assignments = new List<Assignment>
{
    new(
        Id: 1,
        Title: "Bai tap REST API",
        Description: "Xay dung API quan ly bai tap va luot nop.",
        DueDate: new DateOnly(2026, 3, 15),
        IsOpen: true,
        MaxPoints: 10,
        Submissions:
        [
            new Submission("SV001", "received"),
            new Submission("SV002", "graded")
        ]),
    new(
        Id: 2,
        Title: "Bai tap SignalR",
        Description: "Theo doi trang thai nop bai theo thoi gian thuc.",
        DueDate: new DateOnly(2026, 4, 20),
        IsOpen: true,
        MaxPoints: 20,
        Submissions: [new Submission("SV001", "processing")]),
    new(
        Id: 3,
        Title: "Bai tap GraphQL",
        Description: "Xay dung truy van GraphQL cho EduSubmit.",
        DueDate: new DateOnly(2026, 5, 10),
        IsOpen: false,
        MaxPoints: 15,
        Submissions: [])
};

var executor = new SimpleGraphqlExecutor(assignments);
var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    service = "Submission.GraphqlApi",
    graphqlEndpoint = "/graphql",
    restEndpoint = "/api/assignments"
}));

// REST remains available as a fixed-shape response for the byte comparison.
app.MapGet("/api/assignments", () => Results.Ok(assignments));

app.MapPost("/graphql", (GraphqlRequest? request) =>
{
    var response = executor.Execute(request?.Query);
    return response.HasErrors
        ? Results.BadRequest(response)
        : Results.Ok(response);
});

app.Run();

record Assignment(
    int Id,
    string Title,
    string Description,
    DateOnly DueDate,
    bool IsOpen,
    int MaxPoints,
    List<Submission> Submissions);

record Submission(string StudentCode, string Status);

record GraphqlRequest(string? Query);
