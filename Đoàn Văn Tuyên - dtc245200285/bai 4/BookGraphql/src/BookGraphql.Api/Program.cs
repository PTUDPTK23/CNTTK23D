using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var books = new List<Book>
{
    new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
    new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
    new(3, "Tên sách 3", "Tác giả 3", 2020, "Programming"),
    new(4, "Tên sách 4", "Tác giả 4", 2021, "Technology"),
    new(5, "Tên sách 5", "Tác giả 5", 2022, "Programming")
};

app.MapGet("/", () => Results.Ok(new
{
    service = "BookGraphqlApi",
    graphqlEndpoint = "/graphql"
}));

app.MapPost("/graphql", (GraphqlRequest request) => Results.Ok(request));

static List<string> ParseBookFields(string query)
{
    var normalized = Regex.Replace(query, @"\s+", " ");
    var match = Regex.Match(normalized, @"books\s*\{\s*(?<fields>[A-Za-z\s]+?)\s*\}");
    if (!match.Success)
        return [];

    return match.Groups["fields"].Value
        .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Distinct(StringComparer.Ordinal)
        .ToList();
}

app.Run();

record Book(int Id, string Title, string Author, int Year, string Genre);
record GraphqlRequest(string Query);
