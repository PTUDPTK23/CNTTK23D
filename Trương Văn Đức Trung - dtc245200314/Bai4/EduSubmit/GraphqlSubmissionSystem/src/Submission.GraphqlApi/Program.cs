var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var assignments = new List<Assignment>
{
    new(
        1,
        "Bai tap REST API",
        "Xay dung API quan ly bai tap va luot nop. Bai tap nay co mo ta dai de minh hoa phan hoi REST day du.",
        new DateOnly(2026, 3, 15),
        true,
        100,
        [new("SV001", "received"), new("SV002", "graded")]),
    new(
        2,
        "Bai tap SignalR",
        "Theo doi trang thai bai nop theo thoi gian thuc.",
        new DateOnly(2026, 4, 1),
        true,
        100,
        [new("SV001", "processing")]),
    new(
        3,
        "Bai tap GraphQL",
        "Truy van danh sach bai tap bang GraphQL.",
        new DateOnly(2026, 4, 15),
        false,
        100,
        [])
};

app.MapGet("/", () => Results.Ok(new
{
    service = "Submission.GraphqlApi",
    graphqlEndpoint = "/graphql"
}));
app.MapGet("/api/assignments", () => Results.Ok(assignments));
var executor = new SimpleGraphqlExecutor(assignments);
app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = executor.Execute(request.Query);
    return response.HasErrors ? Results.BadRequest(response) : Results.Ok(response);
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


