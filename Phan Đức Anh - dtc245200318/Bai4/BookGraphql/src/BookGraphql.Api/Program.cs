using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var books = new List<Book>
{
    new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
    new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
    new(3, "The Pragmatic Programmer", "David Thomas and Andrew Hunt", 2019, "Programming"),
    new(4, "Clean Architecture", "Robert C. Martin", 2017, "Architecture"),
    new(5, "Web API Design", "Brian Mulloy", 2012, "Web")
};

app.MapGet("/", () => Results.Ok(new
{
    service = "BookGraphqlApi",
    graphqlEndpoint = "/graphql"
}));

app.MapPost("/graphql", (GraphqlRequest? request) =>
{
    var response = ExecuteQuery(request?.Query, books);
    return response.HasErrors ? Results.BadRequest(response) : Results.Ok(response);
});

app.Run();

static GraphqlResponse ExecuteQuery(string? query, IReadOnlyList<Book> books)
{
    if (string.IsNullOrWhiteSpace(query))
        return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");

    var selection = Regex.Match(query, @"\bbooks\s*\{(?<fields>[^{}]*)\}", RegexOptions.Singleline);
    if (!selection.Success)
        return GraphqlResponse.FromError("Truy van can co dang: query { books { id title } }.");

    var fields = Regex.Matches(selection.Groups["fields"].Value, @"[A-Za-z_][A-Za-z0-9_]*")
        .Select(m => m.Value)
        .Distinct(StringComparer.Ordinal)
        .ToArray();
    if (fields.Length == 0)
        return GraphqlResponse.FromError("Truy van books phai yeu cau it nhat mot truong.");

    string[] supported = ["id", "title", "author", "year", "genre"];
    var unknown = fields.Except(supported, StringComparer.Ordinal).ToArray();
    if (unknown.Length > 0)
        return GraphqlResponse.FromError($"Truong khong ho tro: {string.Join(", ", unknown)}. Cac truong ho tro: {string.Join(", ", supported)}.");

    var shapedBooks = books.Select(book => ShapeBook(book, fields)).ToArray();
    return GraphqlResponse.FromData(new Dictionary<string, object?> { ["books"] = shapedBooks });
}

static Dictionary<string, object?> ShapeBook(Book book, IReadOnlyList<string> fields)
{
    var result = new Dictionary<string, object?>();
    foreach (var field in fields)
    {
        result[field] = field switch
        {
            "id" => book.Id,
            "title" => book.Title,
            "author" => book.Author,
            "year" => book.Year,
            "genre" => book.Genre,
            _ => null
        };
    }
    return result;
}

sealed record Book(int Id, string Title, string Author, int Year, string Genre);
sealed record GraphqlRequest(string? Query);
sealed record GraphqlResponse(Dictionary<string, object?>? Data, string[]? Errors)
{
    [JsonIgnore]
    public bool HasErrors => Errors is { Length: > 0 };

    public static GraphqlResponse FromData(Dictionary<string, object?> data) => new(data, null);
    public static GraphqlResponse FromError(string message) => new(null, [message]);
}
