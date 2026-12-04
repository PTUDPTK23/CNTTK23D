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

// Tam tra ve danh sach truong doc duoc de kiem tra ParseBookFields.
app.MapPost("/graphql", (GraphqlRequest request) =>
    Results.Ok(new { fields = ParseBookFields(request.Query ?? "") }));

app.Run();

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

// Luoc do SDL (hop dong):
// type Book  { id: ID!  title: String!  author: String!  year: Int  genre: String }
// type Query { books: [Book!]! }
// Ten truong trong truy van viet camelCase (title), thuoc tinh C# viet PascalCase (Title).
record Book(int Id, string Title, string Author, int Year, string Genre);
