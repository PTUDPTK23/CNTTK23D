var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var books = BookCatalog.Create();

app.MapGet("/", () => Results.Ok(new
{
    service = "BookGraphqlApi",
    graphqlEndpoint = "/graphql"
}));

app.MapPost("/graphql", (GraphqlRequest request) =>
    Results.Ok(new { accepted = request.Query }));

app.Run();

record GraphqlRequest(string? Query);
