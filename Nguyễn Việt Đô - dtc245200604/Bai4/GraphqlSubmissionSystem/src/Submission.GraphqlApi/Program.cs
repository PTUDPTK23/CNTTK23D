using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 64 * 1024);
if (string.IsNullOrWhiteSpace(builder.Configuration["urls"]))
    builder.WebHost.UseUrls("http://localhost:5000");
var app = builder.Build();

List<Assignment> assignments =
[
    new(1, "Bai tap REST API", "Xay dung API quan ly bai tap va luot nop.", new(2026, 3, 15), true, 100,
        [new("SV001", "received"), new("SV002", "graded")]),
    new(2, "Bai tap SignalR", "Gui trang thai luot nop theo thoi gian thuc.", new(2026, 3, 22), true, 100,
        [new("SV001", "processing")]),
    new(3, "Bai tap GraphQL", "Truy van cac truong can thiet cho tung man hinh.", new(2026, 3, 29), false, 100, [])
];

app.MapGet("/", () => Results.Ok(new { service = "Submission.GraphqlApi", graphqlEndpoint = "/graphql" }));
app.MapGet("/api/assignments", () =>
{
    // Kestrel sẽ tuần tự hóa sau khi thoát lock, nên trả bản sao của các danh sách con.
    lock (assignments)
        return Results.Ok(assignments.Select(a => a with { Submissions = [.. a.Submissions] }).ToArray());
});
app.MapGet("/graphql/schema", () => Results.Text(SimpleGraphqlExecutor.Schema, "text/plain"));
var executor = new SimpleGraphqlExecutor(assignments);
app.MapPost("/graphql", async (HttpRequest request) =>
{
    if (!request.HasJsonContentType())
        return SimpleGraphqlExecutor.Error("Content-Type phai la application/json.", StatusCodes.Status415UnsupportedMediaType);

    GraphqlRequest? body;
    try
    {
        body = await request.ReadFromJsonAsync<GraphqlRequest>(request.HttpContext.RequestAborted);
    }
    catch (JsonException)
    {
        return SimpleGraphqlExecutor.Error("Than yeu cau JSON khong hop le.");
    }
    catch (InvalidOperationException)
    {
        return SimpleGraphqlExecutor.Error("Charset JSON khong hop le.");
    }
    catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
    {
        return SimpleGraphqlExecutor.Error("Than yeu cau qua 64 KiB.", StatusCodes.Status413PayloadTooLarge);
    }

    return body is null
        ? SimpleGraphqlExecutor.Error("Than yeu cau phai la mot doi tuong JSON.")
        : executor.Execute(body.Query, body.Variables);
});
app.Run();

sealed record GraphqlRequest(string? Query = null, JsonElement Variables = default);

sealed record Assignment(int Id, string Title, string Description, DateOnly DueDate, bool IsOpen, int MaxPoints,
    List<Submission> Submissions);
sealed record Submission(string StudentCode, string Status);
