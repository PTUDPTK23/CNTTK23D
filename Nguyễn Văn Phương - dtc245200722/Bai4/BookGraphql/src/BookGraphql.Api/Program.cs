// Luoc do (SDL) - hop dong giua may chu va may khach:
//
// type Book {
//   id: ID!
//   title: String!
//   author: String!
//   year: Int
//   genre: String
// }
// type Query {
//   books: [Book!]!
// }

using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Du lieu mau trong bo nho (thay cho CSDL)
var books = new List<Book>
{
    new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
    new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
    new(3, "Clean Code", "Robert C. Martin", 2008, "Programming"),
    new(4, "Building Microservices", "Sam Newman", 2021, "Architecture"),
    new(5, "Learning GraphQL", "Eve Porcello", 2018, "Web")
};

// GET / : gioi thieu dich vu
app.MapGet("/", () => Results.Ok(new { service = "BookGraphqlApi", graphqlEndpoint = "/graphql" }));

// Mot diem cuoi duy nhat cho moi truy van: POST /graphql, than { "query": "..." }
app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = ExecuteQuery(request.Query, books);
    // Co loi -> 400, hop le -> 200; than luon la GraphqlResponse
    return response.HasErrors
        ? Results.BadRequest(response)
        : Results.Ok(response);
});

app.Run();

// Buoc 4: doc danh sach truong trong "books { ... }" bang Regex
// Vi du: "query { books { id title } }" -> ["id", "title"]
static List<string> ParseBookFields(string query)
{
    // Gom moi khoang trang/xuong dong thanh 1 dau cach
    var normalized = Regex.Replace(query, @"\s+", " ");
    // books, khoang trang tuy y, {, nhom "fields" gom chu cai va khoang trang, }
    var match = Regex.Match(normalized,
        @"books\s*\{\s*(?<fields>[A-Za-z\s]+?)\s*\}",
        RegexOptions.IgnoreCase);
    if (!match.Success)
    {
        return [];
    }
    return match.Groups["fields"].Value
        .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Distinct(StringComparer.Ordinal)
        .ToList();
}

// Buoc 5: kiem tra theo 4 nac, sai o nac nao tra loi ngay o nac do
static GraphqlResponse ExecuteQuery(string? query, List<Book> books)
{
    // Nac 1: truy van rong
    if (string.IsNullOrWhiteSpace(query))
    {
        return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");
    }

    // Nac 2: phai co dang books { ... }
    var requestedFields = ParseBookFields(query);
    if (requestedFields.Count == 0)
    {
        return GraphqlResponse.FromError("Truy van can co dang: query { books { id title } }.");
    }

    // Nac 3: doi chieu "luoc do" thu nho (phan biet hoa thuong)
    var supportedFields = new HashSet<string>(StringComparer.Ordinal)
    {
        "id", "title", "author", "year", "genre"
    };
    var unsupported = requestedFields.Where(f => !supportedFields.Contains(f)).ToArray();
    if (unsupported.Length > 0)
    {
        return GraphqlResponse.FromError(
            $"Truong khong ho tro: {string.Join(", ", unsupported)}. " +
            $"Cac truong ho tro: {string.Join(", ", supportedFields)}");
    }

    // Nac 4: goi bo phan giai cho tung cuon sach
    var shaped = books.Select(b => ShapeBook(b, requestedFields)).ToArray();
    return GraphqlResponse.FromData(new() { ["books"] = shaped });
}

// Buoc 6: bo phan giai muc doi tuong, chi giu lai khoa duoc hoi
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

// Than yeu cau GraphQL: khoa "query" khop thuoc tinh Query
record GraphqlRequest(string? Query);

// Phan hoi GraphQL: co data khi thanh cong, errors khi that bai
sealed record GraphqlResponse(Dictionary<string, object?>? Data, string[]? Errors)
{
    // Khong dua vao JSON: chi dung noi bo de chon 200/400 (khong phai chuan GraphQL)
    [JsonIgnore]
    public bool HasErrors => Errors is { Length: > 0 };

    public static GraphqlResponse FromData(Dictionary<string, object?> data) => new(data, null);

    public static GraphqlResponse FromError(string message) => new(null, [message]);
}

// Kieu du lieu C#: ten thuoc tinh PascalCase khop voi truong camelCase trong luoc do
record Book(int Id, string Title, string Author, int Year, string Genre);
