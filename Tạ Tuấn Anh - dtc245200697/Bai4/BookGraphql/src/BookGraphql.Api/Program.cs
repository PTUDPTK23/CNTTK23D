
var books = new List<Book>
{
    new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
    new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
    new(3, "Clean Code", "Robert C. Martin", 2008, "Programming"),
    new(4, "The Pragmatic Programmer", "Andrew Hunt", 1999, "Programming"),
    new(5, "Refactoring", "Martin Fowler", 2018, "Software Engineering")
};

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    service = "BookGraphqlApi",
    graphqlEndpoint = "/graphql"
}));

app.MapPost("/graphql", (GraphqlRequest request) =>
{
    return Results.Ok(request);
});

app.Run();

record GraphqlRequest(string Query);

record Book(
    int Id,
    string Title,
    string Author,
    int Year,
    string Genre
);
