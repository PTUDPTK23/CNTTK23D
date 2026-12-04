// Lược đồ (SDL) – hợp đồng giữa máy chủ và máy khách:
//
//   type Book {
//     id: ID!
//     title: String!
//     author: String!
//     year: Int
//     genre: String
//   }
//
//   type Query {
//     books: [Book!]!
//   }
//
// Tên trường trong truy vấn viết camelCase (title), thuộc tính C# viết PascalCase (Title).

using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Dữ liệu mẫu trong bộ nhớ (thay cho CSDL)
var books = new List<Book>
{
    new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
    new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
    new(3, "Clean Code", "Robert C. Martin", 2008, "Programming"),
    new(4, "Learning GraphQL", "Eve Porcello", 2018, "Web"),
    new(5, "Distributed Systems", "Maarten van Steen", 2017, "Architecture")
};

app.MapGet("/", () => Results.Ok(new
{
    service = "BookGraphqlApi",
    graphqlEndpoint = "/graphql"
}));

// Một điểm cuối duy nhất cho mọi truy vấn (so với Bài 2: không có /api/books, /api/books/{id}...)
// ASP.NET Core tự đọc thân JSON { "query": "..." } thành record GraphqlRequest (model binding).
app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = ExecuteQuery(request.Query, books);

    // Có lỗi -> 400, hợp lệ -> 200. Thân luôn là GraphqlResponse.
    return response.HasErrors
        ? Results.BadRequest(response)
        : Results.Ok(response);
});

app.Run();

// Bước 5 – kiểm tra theo 4 nấc, sai ở nấc nào thì trả lỗi ngay ở nấc đó
static GraphqlResponse ExecuteQuery(string? query, List<Book> books)
{
    // Nấc 1: truy vấn rỗng?
    if (string.IsNullOrWhiteSpace(query))
    {
        return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");
    }

    // Nấc 2: đúng dạng books { ... }?  (phân tích cú pháp)
    var requestedFields = ParseBookFields(query);
    if (requestedFields.Count == 0)
    {
        return GraphqlResponse.FromError("Truy van can co dang: query { books { id title } }.");
    }

    // Nấc 3: trường có trong lược đồ?  (kiểm tra theo lược đồ, chưa chạm dữ liệu)
    var supportedFields = new HashSet<string>(StringComparer.Ordinal)
    {
        "id", "title", "author", "year", "genre"   // "lược đồ" thu nhỏ
    };

    var unsupported = requestedFields
        .Where(f => !supportedFields.Contains(f))
        .ToArray();

    if (unsupported.Length > 0)
    {
        return GraphqlResponse.FromError(
            $"Truong khong ho tro: {string.Join(", ", unsupported)}. " +
            $"Cac truong ho tro: {string.Join(", ", supportedFields)}");
    }

    // Nấc 4: thực thi – gọi bộ phân giải cho từng cuốn, chỉ giữ trường được hỏi
    var shaped = books.Select(b => ShapeBook(b, requestedFields)).ToArray();
    return GraphqlResponse.FromData(new() { ["books"] = shaped });
}

// Bước 6 – bộ phân giải (resolver) mức đối tượng: mỗi trường một nhánh lấy giá trị.
// Dictionary -> JSON: khóa nào có trong từ điển thì xuất hiện trong JSON;
// trường không được hỏi thì không có khóa (không phải null).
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

// Bước 4 – đọc danh sách trường được hỏi trong "books { ... }"
// Ví dụ: "query { books { id title } }" -> ["id", "title"]
// Bản học tập: không hiểu truy vấn lồng, argument, alias.
static List<string> ParseBookFields(string query)
{
    // Gộp mọi khoảng trắng (xuống dòng, tab...) thành một dấu cách
    var normalized = Regex.Replace(query, @"\s+", " ");

    // books        : chữ "books"
    // \s*\{        : có thể có khoảng trắng, rồi dấu { (phải thoát)
    // (?<fields>…) : nhóm đặt tên "fields"
    // [A-Za-z\s]+? : chữ cái và khoảng trắng, ít nhất 1 ký tự (lười)
    // \s*\}        : dấu } đóng
    var match = Regex.Match(
        normalized,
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

// Kiểu dữ liệu C# – cài đặt của type Book trong lược đồ
record Book(int Id, string Title, string Author, int Year, string Genre);

// Hợp đồng thân yêu cầu: khóa "query" khớp thuộc tính Query (không phân biệt hoa thường)
record GraphqlRequest(string? Query);

// Phản hồi GraphQL: có data khi thành công hoặc errors khi thất bại.
// Chuẩn GraphQL: errors là mảng đối tượng { message, locations, path }; bản học tập rút gọn thành mảng chuỗi.
sealed record GraphqlResponse(Dictionary<string, object?>? Data, string[]? Errors)
{
    // [JsonIgnore]: HasErrors chỉ dùng trong code, không được lộ ra JSON (không thuộc chuẩn GraphQL)
    [JsonIgnore]
    public bool HasErrors => Errors is { Length: > 0 };

    public static GraphqlResponse FromData(Dictionary<string, object?> data) => new(data, null);

    public static GraphqlResponse FromError(string message) => new(null, [message]);
}
