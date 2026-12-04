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
    // Tam thoi tra lai yeu cau de kiem tra model binding (buoc 5 se thay bang ExecuteQuery)
    return Results.Ok(request);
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

// Than yeu cau GraphQL: khoa "query" khop thuoc tinh Query
record GraphqlRequest(string? Query);

// Kieu du lieu C#: ten thuoc tinh PascalCase khop voi truong camelCase trong luoc do
record Book(int Id, string Title, string Author, int Year, string Genre);
