using System.Text.RegularExpressions;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    service = "BookGraphqlApi",
    graphqlEndpoint = "/graphql"
}));

app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = BookQuery.Execute(request.Query);
    return response.Errors is null ? Results.Ok(response) : Results.BadRequest(response);
});

app.Run();

static partial class BookQuery
{
    private static readonly string[] SupportedFields = ["id", "title", "author", "year", "genre"];

    public static GraphqlResponse Execute(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return new(Errors: ["Truy van GraphQL khong duoc rong."]);

        var match = BookSelection().Match(query);
        if (!match.Success)
            return new(Errors: ["Truy van can co dang: query { books { id title } }."]);

        var fields = match.Groups["field"].Captures.Select(capture => capture.Value)
            .Distinct(StringComparer.Ordinal).ToArray();
        var unsupported = fields.Except(SupportedFields, StringComparer.Ordinal).ToArray();
        if (unsupported.Length > 0)
            return new(Errors: [$"Truong khong ho tro: {string.Join(", ", unsupported)}."]);

        return new(Data: new() { ["books"] = Book.Catalog.Select(book => ShapeBook(book, fields)).ToArray() });
    }

    private static Dictionary<string, object?> ShapeBook(Book book, IEnumerable<string> fields)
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
                _ => throw new InvalidOperationException($"Truong chua co resolver: {field}")
            };
        }

        return result;
    }

    [GeneratedRegex(@"\A\s*(?:query\s*)?\{\s*books\s*\{\s*(?<field>[_A-Za-z][_0-9A-Za-z]*)(?:[\s,]+(?<field>[_A-Za-z][_0-9A-Za-z]*))*[\s,]*\}\s*\}\s*\z")]
    private static partial Regex BookSelection();
}

sealed record GraphqlRequest(string? Query);
sealed record GraphqlResponse(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    Dictionary<string, object?>? Data = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string[]? Errors = null);
