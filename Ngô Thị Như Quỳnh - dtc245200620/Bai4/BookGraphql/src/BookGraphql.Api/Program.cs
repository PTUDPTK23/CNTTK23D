using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(builder.Configuration["urls"] ?? "http://localhost:5200");
var app = builder.Build();
var books = BookData.Create();
app.MapGet("/", () => Results.Ok(new { service = "BookGraphqlApi", graphqlEndpoint = "/graphql" }));
app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = ExecuteQuery(request.Query, books);
    return response.HasErrors ? Results.BadRequest(response) : Results.Ok(response);
});
app.Run();

static List<string> ParseBookFields(string query)
{
    var normalized = Regex.Replace(query, @"\s+", " ");
    // Ban giao trinh: chi tim selection phang; khong phai parser GraphQL day du.
    var match = Regex.Match(normalized, @"books\s*\{\s*(?<fields>[A-Za-z\s]+?)\s*\}",
        RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
    return !match.Success ? [] : match.Groups["fields"].Value
        .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Distinct(StringComparer.Ordinal).ToList();
}

static GraphqlResponse ExecuteQuery(string? query, List<Book> books)
{
    if (string.IsNullOrWhiteSpace(query))
        return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");
    var fields = ParseBookFields(query);
    if (fields.Count == 0)
        return GraphqlResponse.FromError("Truy van can co dang: query { books { id title } }.");
    var supported = new HashSet<string>(StringComparer.Ordinal) { "id", "title", "author", "year", "genre" };
    var unsupported = fields.Where(f => !supported.Contains(f)).ToArray();
    if (unsupported.Length > 0)
        return GraphqlResponse.FromError($"Truong khong ho tro: {string.Join(", ", unsupported)}. Cac truong ho tro: id, title, author, year, genre.");
    return GraphqlResponse.FromData(new() { ["books"] = books.Select(b => ShapeBook(b, fields)).ToArray() });
}

static Dictionary<string, object?> ShapeBook(Book book, IReadOnlyList<string> fields)
{
    var shaped = new Dictionary<string, object?>();
    foreach (var field in fields)
        shaped[field] = field switch
        {
            "id" => book.Id,
            "title" => book.Title,
            "author" => book.Author,
            "year" => book.Year,
            "genre" => book.Genre,
            _ => throw new InvalidOperationException("Truong chua duoc kiem tra.")
        };
    return shaped;
}
