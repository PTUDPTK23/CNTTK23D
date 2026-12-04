using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
var assignments = new List<Assignment>
{
    new(1, "Bai tap REST API", "Xay dung API quan ly bai tap va luot nop.",
        new DateOnly(2026, 3, 15), true, 100,
        [new("SV001", "received"), new("SV002", "graded")]),
    new(2, "Bai tap SignalR", "Theo doi trang thai luot nop theo thoi gian thuc.",
        new DateOnly(2026, 4, 15), true, 100,
        [new("SV001", "processing")]),
    new(3, "Bai tap GraphQL", "Truy van danh sach bai tap bang GraphQL.",
        new DateOnly(2026, 5, 15), false, 100, [])
};
var executor = new SimpleGraphqlExecutor(assignments);
var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    service = "EduSubmit.GraphqlApi",
    restEndpoint = "/api/assignments",
    graphqlEndpoint = "/graphql"
}));
app.MapGet("/api/assignments", () => Results.Ok(assignments));
app.MapPost("/graphql", (GraphqlRequest? request) =>
{
    var response = executor.Execute(request?.Query);
    return response.HasErrors ? Results.BadRequest(response) : Results.Ok(response);
});

app.Run();

sealed record Assignment(int Id, string Title, string Description, DateOnly DueDate,
    bool IsOpen, int MaxPoints, List<Submission> Submissions);
sealed record Submission(string StudentCode, string Status);
sealed record GraphqlRequest(string? Query);
sealed record GraphqlResponse(Dictionary<string, object?>? Data, string[]? Errors)
{
    [JsonIgnore]
    public bool HasErrors => Errors is { Length: > 0 };
    public static GraphqlResponse FromData(Dictionary<string, object?> data) => new(data, null);
    public static GraphqlResponse FromError(string message) => new(null, [message]);
}
