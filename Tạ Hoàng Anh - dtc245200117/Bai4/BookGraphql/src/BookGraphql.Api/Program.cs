using System.Text.RegularExpressions;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// SDL (hợp đồng):
// type Book { id: ID!, title: String!, author: String!, year: Int, genre: String }
// type Query { books: [Book!]! }
// Tên trường trong query dùng camelCase; thuộc tính C# dùng PascalCase.
var books = new List<Book>
{
    new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
    new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
    new(3, "Clean Architecture", "Robert C. Martin", 2017, "Architecture"),
    new(4, "The Pragmatic Programmer", "David Thomas", 2019, "Programming"),
    new(5, "Web API Design", "Brian Mulloy", 2012, "Web")
};

app.MapGet("/", () => Results.Ok(new
{
    service = "BookGraphqlApi",
    graphqlEndpoint = "/graphql"
}));

app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = ExecuteQuery(request.Query, books);
    return response.HasErrors
        ? Results.BadRequest(response)
        : Results.Ok(response);
});

app.Run();

static List<string> ParseBookFields(string query)
{
    var normalized = Regex.Replace(query, @"\s+", " ");
    var match = Regex.Match(normalized,
        @"books\s*\{\s*(?<fields>[A-Za-z\s]+?)\s*\}",
        RegexOptions.IgnoreCase);

    if (!match.Success)
        return [];

    return match.Groups["fields"].Value
        .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Distinct(StringComparer.Ordinal)
        .ToList();
}

static GraphqlResponse ExecuteQuery(string? query, List<Book> books)
{
    // Nấc 1: yêu cầu phải có nội dung.
    if (string.IsNullOrWhiteSpace(query))
        return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");

    // Nấc 2: yêu cầu phải có cấu trúc books { ... }.
    var requestedFields = ParseBookFields(query);
    if (requestedFields.Count == 0)
        return GraphqlResponse.FromError("Truy van can co dang: query { books { id title } }");

    // Nấc 3: chỉ chấp nhận các trường trong SDL thu nhỏ.
    var supportedFields = new HashSet<string>(StringComparer.Ordinal)
    {
        "id", "title", "author", "year", "genre"
    };
    var unsupportedFields = requestedFields
        .Where(field => !supportedFields.Contains(field))
        .ToArray();
    if (unsupportedFields.Length > 0)
        return GraphqlResponse.FromError(
            $"Truong khong ho tro: {string.Join(", ", unsupportedFields)}. Cac truong ho tro: {string.Join(", ", supportedFields)}");

    // Nấc 4: phân giải mỗi cuốn theo đúng các trường được hỏi.
    var shapedBooks = books.Select(book => ShapeBook(book, requestedFields)).ToArray();
    return GraphqlResponse.FromData(new Dictionary<string, object?> { ["books"] = shapedBooks });
}

static Dictionary<string, object?> ShapeBook(Book book, List<string> fields)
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

record GraphqlRequest(string Query);

record Book(int Id, string Title, string Author, int Year, string Genre);

sealed record GraphqlResponse(Dictionary<string, object?>? Data, string[]? Errors)
{
    [JsonIgnore]
    public bool HasErrors => Errors is { Length: > 0 };

    public static GraphqlResponse FromData(Dictionary<string, object?> data) => new(data, null);
    public static GraphqlResponse FromError(string message) => new(null, [message]);
}
