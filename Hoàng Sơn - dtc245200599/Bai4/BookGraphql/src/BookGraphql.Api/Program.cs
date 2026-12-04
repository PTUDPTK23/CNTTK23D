using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var books = new List<Book>
{
    new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
    new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
    new(3, "Clean Code", "Robert C. Martin", 2008, "Programming"),
    new(4, "The Pragmatic Programmer", "David Thomas and Andrew Hunt", 2019, "Programming"),
    new(5, "Refactoring", "Martin Fowler", 2018, "Software Design")
};

app.MapGet("/", () => Results.Ok(new
{
    service = "BookGraphqlApi",
    graphqlEndpoint = "/graphql"
}));

app.MapPost("/graphql", (GraphqlRequest request) =>
    Results.Ok(new { fields = ParseBookFields(request.Query ?? "") }));

app.Run();

static List<string> ParseBookFields(string query)
{
    var normalized = Regex.Replace(query, @"\s+", " ").Trim();
    var match = Regex.Match(
        normalized,
        @"\A(?:query\s*)?\{\s*books\s*\{\s*(?<fields>[A-Za-z\s]+?)\s*\}\s*\}\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    if (!match.Success)
    {
        return [];
    }

    return match.Groups["fields"].Value
        .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Distinct(StringComparer.Ordinal)
        .ToList();
}

record Book(int Id, string Title, string Author, int Year, string Genre);
record GraphqlRequest(string? Query);
