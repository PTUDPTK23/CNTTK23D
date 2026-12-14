using System.Text.Json;
using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5200");
var app = builder.Build();

var books = new[]
{
    new Book(1, "C# in Depth", "Jon Skeet", 2019, "Programming", 10),
    new Book(2, "Clean Code", "Robert C. Martin", 2008, "Software", 9),
    new Book(3, "The Pragmatic Programmer", "David Thomas", 2019, "Software", 9),
    new Book(4, "Design Patterns", "Erich Gamma", 1994, "Software", 8),
    new Book(5, "Refactoring", "Martin Fowler", 2018, "Software", 9)
};
var fields = new Dictionary<string, Func<Book, object>>(StringComparer.Ordinal)
{
    ["id"] = b => b.Id, ["title"] = b => b.Title, ["author"] = b => b.Author,
    ["year"] = b => b.Year, ["genre"] = b => b.Genre, ["maxPoints"] = b => b.MaxPoints
};

app.MapGet("/", () => Results.Ok(new { service = "BookGraphqlApi", graphqlEndpoint = "/graphql" }));
app.MapPost("/graphql", async (HttpRequest request) =>
{
    if (!request.HasJsonContentType()) return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
    GraphqlRequest? input;
    try { input = await request.ReadFromJsonAsync<GraphqlRequest>(); }
    catch (JsonException) { return Results.BadRequest(new { errors = new[] { "Body JSON không hợp lệ." } }); }
    if (input is null || string.IsNullOrWhiteSpace(input.Query)) return Results.BadRequest(new { errors = new[] { "Query không được để trống." } });
    var query = input.Query;
    if (!query.Contains("{", StringComparison.Ordinal) || !query.Contains("}", StringComparison.Ordinal))
        return Results.BadRequest(new { errors = new[] { "Cú pháp query không hợp lệ." } });
    var selected = Regex.Matches(query, @"\b[A-Za-z_][A-Za-z0-9_]*\b").Select(m => m.Value)
        .Where(n => n is not ("query" or "books" or "bookGraphql" or "BookGraphql" or "data" or "true" or "false"))
        .Distinct(StringComparer.Ordinal).ToArray();
    var invalid = selected.Where(f => !fields.ContainsKey(f)).ToArray();
    if (selected.Length == 0 || invalid.Length > 0) return Results.BadRequest(new { errors = new[] { $"Field không được hỗ trợ: {string.Join(", ", invalid)}" } });
    var result = books.Select(book => selected.ToDictionary(f => f, f => fields[f](book), StringComparer.Ordinal)).ToArray();
    return Results.Ok(new { data = new Dictionary<string, object> { ["books"] = result } });
});
app.Run();

record Book(int Id, string Title, string Author, int Year, string Genre, int MaxPoints);
record GraphqlRequest(string Query);
