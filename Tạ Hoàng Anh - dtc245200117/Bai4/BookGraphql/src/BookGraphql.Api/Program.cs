using System.Text.RegularExpressions;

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

// Bước 3: tạm trả lại request; ExecuteQuery sẽ được thêm ở bước 5.
app.MapPost("/graphql", (GraphqlRequest request) => Results.Ok(request));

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

record GraphqlRequest(string Query);

record Book(int Id, string Title, string Author, int Year, string Genre);
