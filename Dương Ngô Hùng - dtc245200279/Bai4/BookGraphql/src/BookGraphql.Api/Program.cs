using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Du lieu mau trong bo nho, thay cho CSDL.
var books = new List<Book>
{
    new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
    new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
    new(3, "Clean Code", "Robert C. Martin", 2008, "Programming"),
    new(4, "ASP.NET Core in Action", "Andrew Lock", 2023, "Web"),
    new(5, "Learning GraphQL", "Eve Porcello", 2018, "Web")
};

app.MapGet("/", () => Results.Ok(new { service = "BookGraphqlApi", graphqlEndpoint = "/graphql" }));

app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = ExecuteQuery(request.Query, books);
    return response.HasErrors ? Results.BadRequest(response) : Results.Ok(response);
});

app.Run();

// Kiem tra theo 4 nac: sai o nac nao thi tra loi ngay o nac do, khong chay tiep.
static GraphqlResponse ExecuteQuery(string? query, List<Book> books)
{
    if (string.IsNullOrWhiteSpace(query))
        return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");

    var requestedFields = ParseBookFields(query);
    if (requestedFields.Count == 0)
        return GraphqlResponse.FromError("Truy van can co dang: query { books { id title } }.");

    // "Luoc do" thu nho: may khach chi duoc chon trong cac truong nay.
    var supportedFields = new HashSet<string>(StringComparer.Ordinal) { "id", "title", "author", "year", "genre" };
    var unsupported = requestedFields.Where(f => !supportedFields.Contains(f)).ToArray();
    if (unsupported.Length > 0)
        return GraphqlResponse.FromError(
            $"Truong khong ho tro: {string.Join(", ", unsupported)}. Cac truong ho tro: {string.Join(", ", supportedFields)}");

    var shaped = books.Select(b => ShapeBook(b, requestedFields)).ToArray();
    return GraphqlResponse.FromData(new() { ["books"] = shaped });
}

// Bo phan giai muc doi tuong: chi dua vao tu dien khoa duoc hoi, nen JSON khong co truong thua.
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

// Ban hoc tap: chi hieu dang "books { truong1 truong2 }", khong hieu truy van long, argument, alias.
static List<string> ParseBookFields(string query)
{
    var normalized = Regex.Replace(query, @"\s+", " ");
    var match = Regex.Match(normalized, @"books\s*\{\s*(?<fields>[A-Za-z\s]+?)\s*\}", RegexOptions.IgnoreCase);
    if (!match.Success)
        return [];
    return match.Groups["fields"].Value
        .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Distinct(StringComparer.Ordinal)
        .ToList();
}

record GraphqlRequest(string? Query);

// Phan hoi chi co "data" (thanh cong) hoac "errors" (that bai); bo khoa null va hasErrors cho dung dang GraphQL.
sealed record GraphqlResponse(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Dictionary<string, object?>? Data,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string[]? Errors)
{
    [JsonIgnore] public bool HasErrors => Errors is { Length: > 0 };
    public static GraphqlResponse FromData(Dictionary<string, object?> data) => new(data, null);
    public static GraphqlResponse FromError(string message) => new(null, [message]);
}

// Luoc do SDL (hop dong):
// type Book  { id: ID!  title: String!  author: String!  year: Int  genre: String }
// type Query { books: [Book!]! }
// Ten truong trong truy van viet camelCase (title), thuoc tinh C# viet PascalCase (Title).
record Book(int Id, string Title, string Author, int Year, string Genre);
