using Submission.GraphqlApi;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var assignments = new List<Assignment>
{
    new(
        1,
        "Bai tap REST API",
        "Xay dung API quan ly bai tap va luot nop.",
        new DateOnly(2026, 3, 15),
        true,
        10,
        [
            new("SV001", "received"),
            new("SV002", "graded")
        ]),
    new(
        2,
        "Bai tap SignalR",
        "Day trang thai cham bai theo thoi gian thuc.",
        new DateOnly(2026, 3, 22),
        true,
        10,
        [
            new("SV001", "processing")
        ]),
    new(
        3,
        "Bai tap GraphQL",
        "Truy van linh hoat danh sach bai tap.",
        new DateOnly(2026, 3, 29),
        false,
        15,
        [])
};

var executor = new SimpleGraphqlExecutor(assignments);

app.MapGet("/", () => Results.Ok(new
{
    service = "Submission.GraphqlApi",
    restEndpoint = "/api/assignments",
    graphqlEndpoint = "/graphql"
}));

app.MapGet("/api/assignments", () => Results.Ok(assignments));

app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = executor.Execute(request.Query);
    return response.HasErrors ? Results.BadRequest(response) : Results.Ok(response);
});

app.Run();
