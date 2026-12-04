var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var assignments = new List<Assignment>
{
    new(
        1, "Bai tap REST API",
        "Xay dung API quan ly bai tap va luot nop.",
        new DateOnly(2026, 3, 15), true,
        [new Submission("SV001", "received"),
         new Submission("SV002", "graded")],
        100),
    new(
        2, "Bai tap SignalR",
        "Thong bao trang thai luot nop theo thoi gian thuc.",
        new DateOnly(2026, 3, 22), true,
        [new Submission("SV001", "processing")],
        50),
    new(
        3, "Bai tap GraphQL",
        "Truy van du lieu bai tap theo cac truong can thiet.",
        new DateOnly(2026, 3, 29), false,
        [],
        100)
};

var executor = new SimpleGraphqlExecutor(assignments);

app.MapGet("/", () => Results.Ok(new
{
    service = "SubmissionGraphqlApi",
    graphqlEndpoint = "/graphql"
}));
app.MapGet("/api/assignments", () => Results.Ok(assignments));

app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = executor.Execute(request.Query);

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
    List<Submission> Submissions, int MaxPoints);
    

record Submission(string StudentCode, string Status);
record GraphqlRequest(string? Query);