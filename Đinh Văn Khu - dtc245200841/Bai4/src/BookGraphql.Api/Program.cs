using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

var books = new List<Book>
{
    new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
    new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
    new(3, "Clean Code", "Robert C. Martin", 2008, "Programming"),
    new(4, "The Pragmatic Programmer", "Andrew Hunt", 2019, "Programming"),
    new(5, "Web API Design", "Brian Mulloy", 2012, "Web")
};
var app = WebApplication.CreateBuilder(args).Build();
app.MapGet("/", () => Results.Ok(new { service = "BookGraphql.Api", graphqlEndpoint = "/graphql" }));
app.MapPost("/graphql", (GraphqlRequest? request) =>
{
    var response = Execute(request?.Query, books);
    return response.HasErrors ? Results.BadRequest(response) : Results.Ok(response);
});
app.Run();

static GraphqlResponse Execute(string? query, IReadOnlyList<Book> books)
{
    if (string.IsNullOrWhiteSpace(query)) return GraphqlResponse.Error("Truy van GraphQL khong duoc rong.");
    var match = Regex.Match(query, @"\bbooks\s*\{(?<fields>[^{}]*)\}", RegexOptions.CultureInvariant);
    if (!match.Success) return GraphqlResponse.Error("Truy van can co dang: query { books { id title } }.");
    var fields = match.Groups["fields"].Value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.Ordinal).ToArray();
    if (fields.Length == 0) return GraphqlResponse.Error("Truy van books can co it nhat mot truong.");
    var supported = new[] { "id", "title", "author", "year", "genre" };
    var unsupported = fields.Except(supported, StringComparer.Ordinal).ToArray();
    if (unsupported.Length > 0) return GraphqlResponse.Error($"Truong khong ho tro: {string.Join(", ", unsupported)}.");
    var rows = books.Select(book =>
    {
        var result = new Dictionary<string, object?>();
        foreach (var field in fields) result[field] = field switch
        {
            "id" => book.Id, "title" => book.Title, "author" => book.Author,
            "year" => book.Year, "genre" => book.Genre, _ => null
        };
        return result;
    }).ToArray();
    return GraphqlResponse.DataResult(new Dictionary<string, object?> { ["books"] = rows });
}

record Book(int Id, string Title, string Author, int Year, string Genre);
record GraphqlRequest(string? Query);
sealed record GraphqlResponse(Dictionary<string, object?>? Data, string[]? Errors, [property: JsonIgnore] bool HasErrors)
{
    public static GraphqlResponse DataResult(Dictionary<string, object?> data) => new(data, null, false);
    public static GraphqlResponse Error(string message) => new(null, [message], true);
}
