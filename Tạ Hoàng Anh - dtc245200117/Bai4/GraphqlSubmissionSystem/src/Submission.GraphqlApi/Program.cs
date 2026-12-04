using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var assignments = new List<Assignment>
{
    new(
        1,
        "Bài tập REST API",
        "Xây dựng API quản lý bài tập và lượt nộp.",
        100,
        new DateOnly(2026, 3, 15),
        true,
        [new("SV001", "received"), new("SV002", "processing")]),
    new(
        2,
        "Bài tập SignalR",
        "Theo dõi trạng thái lượt nộp theo thời gian thực.",
        100,
        new DateOnly(2026, 4, 5),
        true,
        [new("SV001", "graded")]),
    new(
        3,
        "Bài tập GraphQL",
        "Tự xây dựng executor GraphQL tối giản.",
        100,
        new DateOnly(2026, 4, 20),
        false,
        [])
};

var executor = new SimpleGraphqlExecutor(assignments);

app.MapGet("/", () => Results.Ok(new
{
    service = "Submission.GraphqlApi",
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

public sealed record Assignment(
    int Id,
    string Title,
    string Description,
    int MaxPoints,
    DateOnly DueDate,
    bool IsOpen,
    List<Submission> Submissions);

public sealed record Submission(string StudentCode, string Status);

public sealed record GraphqlRequest(string? Query);

public sealed record GraphqlResponse(Dictionary<string, object?>? Data, string[]? Errors)
{
    [JsonIgnore]
    public bool HasErrors => Errors is { Length: > 0 };

    public static GraphqlResponse FromError(string message) => new(null, [message]);
}
