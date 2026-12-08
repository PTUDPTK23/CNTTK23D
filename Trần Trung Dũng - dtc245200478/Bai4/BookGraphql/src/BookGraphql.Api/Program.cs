using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

var books = new List<Book>
{
    new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
    new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
    new(3, "The Pragmatic Programmer", "David Thomas and Andrew Hunt", 2019, "Programming"),
    new(4, "Clean Code", "Robert C. Martin", 2008, "Programming"),
    new(5, "Domain-Driven Design", "Eric Evans", 2003, "Architecture")
};

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    service = "BookGraphqlApi",
    graphqlEndpoint = "/graphql"
}));

app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = ExecuteQuery(request.Query, books);
    return response.HasErrors
        ? (IResult)Results.BadRequest(response)
        : Results.Ok(response);
});

app.Run();

static List<string> ParseBookFields(string query)
{
    var normalized = Regex.Replace(query, @"\s+", " ");
    var match = Regex.Match(
        normalized,
        @"books\s*\{\s*(?<fields>[A-Za-z\s]+?)\s*\}",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    if (!match.Success)
    {
        return [];
    }

    return match.Groups["fields"].Value
        .Split(" ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Distinct(StringComparer.Ordinal)
        .ToList();
}

static GraphqlResponse ExecuteQuery(string? query, IReadOnlyList<Book> books)
{
    if (string.IsNullOrWhiteSpace(query))
    {
        return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");
    }

    var requestedFields = ParseBookFields(query);
    if (requestedFields.Count == 0)
    {
        return GraphqlResponse.FromError(
            "Truy van can co dang: query { books { id title } }.");
    }

    var supportedFields = new HashSet<string>(StringComparer.Ordinal)
    {
        "id", "title", "author", "year", "genre"
    };
    var unsupportedFields = requestedFields
        .Where(field => !supportedFields.Contains(field))
        .ToArray();

    if (unsupportedFields.Length > 0)
    {
        return GraphqlResponse.FromError(
            $"Truong khong ho tro: {string.Join(", ", unsupportedFields)}. " +
            "Cac truong ho tro: id, title, author, year, genre.");
    }

    var shapedBooks = books
        .Select(book => ShapeBook(book, requestedFields))
        .ToArray();

    return GraphqlResponse.FromData(new Dictionary<string, object?>
    {
        ["books"] = shapedBooks
    });
}

static Dictionary<string, object?> ShapeBook(Book book, IReadOnlyList<string> fields)
{
    var shaped = new Dictionary<string, object?>();

    foreach (var field in fields)
    {
        shaped[field] = field switch
        {
            "id" => book.Id,
            "title" => book.Title,
            "author" => book.Author,
            "year" => book.Year,
            "genre" => book.Genre,
            _ => null
        };
    }

    return shaped;
}

sealed record Book(int Id, string Title, string Author, int Year, string Genre);
sealed record GraphqlRequest(string? Query);

sealed record GraphqlResponse(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    Dictionary<string, object?>? Data,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string[]? Errors)
{
    [JsonIgnore]
    public bool HasErrors => Errors is { Length: > 0 };

    public static GraphqlResponse FromData(Dictionary<string, object?> data) => new(data, null);

    public static GraphqlResponse FromError(string message) => new(null, [message]);
}
