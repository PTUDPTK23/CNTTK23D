using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

// Luoc do (SDL) - hop dong giua may khach va may chu:
//
// type Book {
//   id: ID!
//   title: String!
//   author: String!
//   year: Int
//   genre: String
// }
//
// type Query {
//   books: [Book!]!
// }

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Du lieu mau trong bo nho (thay cho CSDL); books: [Book!]! <-> List<Book>
var books = new List<Book>
{
    new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
    new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
    new(3, "Clean Code", "Robert C. Martin", 2008, "Programming"),
    new(4, "RESTful Web APIs", "Leonard Richardson", 2013, "Web"),
    new(5, "Learning GraphQL", "Eve Porcello", 2018, "Web")
};

app.Logger.LogInformation("Da nap {Count} cuon sach vao bo nho.", books.Count);

app.MapGet("/", () => Results.Ok(new
{
    service = "BookGraphqlApi",
    graphqlEndpoint = "/graphql"
}));

// Mot diem cuoi duy nhat cho moi truy van (khong co /api/books, /api/books/{id}...)
app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = ExecuteQuery(request.Query, books);
    return response.HasErrors
        ? Results.BadRequest(response)
        : Results.Ok(response);
});

app.Run();

// Bo thuc thi: kiem tra theo 4 nac, sai o nac nao tra loi ngay o nac do.
static GraphqlResponse ExecuteQuery(string? query, List<Book> books)
{
    // Nac 1: rong?
    if (string.IsNullOrWhiteSpace(query))
        return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");

    // Nac 2: dung dang books { ... }? (phan tich cu phap)
    var requestedFields = ParseBookFields(query);
    if (requestedFields.Count == 0)
        return GraphqlResponse.FromError("Truy van can co dang: query { books { id title } }.");

    // Nac 3: truong co trong luoc do? ("luoc do" thu nho, phan biet hoa thuong)
    var supportedFields = new HashSet<string>(StringComparer.Ordinal)
        { "id", "title", "author", "year", "genre" };
    var unsupported = requestedFields
        .Where(f => !supportedFields.Contains(f))
        .ToArray();
    if (unsupported.Length > 0)
        return GraphqlResponse.FromError(
            $"Truong khong ho tro: {string.Join(", ", unsupported)}. Cac truong ho tro: {string.Join(", ", supportedFields)}");

    // Nac 4: thuc thi - goi bo phan giai cho tung cuon, chi giu truong duoc hoi
    var shaped = books.Select(b => ShapeBook(b, requestedFields)).ToArray();
    return GraphqlResponse.FromData(new() { ["books"] = shaped });
}

// Bo phan giai (resolver) muc doi tuong: moi truong mot nhanh lay gia tri.
// Dictionary -> JSON: khoa nao co trong tu dien thi xuat hien trong JSON; truong khong duoc hoi thi khong co khoa.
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

// Doc danh sach truong trong "books { ... }".
// Ban hoc tap: khong hieu truy van long, argument, alias (he thong that dung parser cua thu vien).
static List<string> ParseBookFields(string query)
{
    // Gop moi khoang trang (xuong dong, tab, nhieu dau cach) thanh 1 dau cach
    var normalized = Regex.Replace(query, @"\s+", " ");

    // books \s* \{ \s* (?<fields> chu cai va khoang trang, it nhat 1) \s* \}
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

// Hop dong than yeu cau: { "query": "..." } (khoa "query" khop thuoc tinh Query, khong phan biet hoa thuong)
record GraphqlRequest(string Query);

// Phan hoi GraphQL: co data khi thanh cong hoac errors khi that bai.
sealed record GraphqlResponse(Dictionary<string, object?>? Data, string[]? Errors)
{
    // Chi dung trong may chu de chon 200/400; [JsonIgnore] de JSON khong co them khoa "hasErrors" (khong thuoc chuan GraphQL)
    [JsonIgnore]
    public bool HasErrors => Errors is { Length: > 0 };

    public static GraphqlResponse FromData(Dictionary<string, object?> data) => new(data, null);

    public static GraphqlResponse FromError(string message) => new(null, [message]);
}

// Kieu du lieu C# - cai dat cua type Book trong SDL
// id: ID! -> int Id, title: String! -> string Title, author: String! -> string Author,
// year: Int -> int Year, genre: String -> string Genre
record Book(int Id, string Title, string Author, int Year, string Genre);
