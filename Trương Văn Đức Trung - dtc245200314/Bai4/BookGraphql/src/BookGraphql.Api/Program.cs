var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var books = BookCatalog.Create();

app.MapGet("/", () => Results.Ok(new
{
    service = "BookGraphqlApi",
    graphqlEndpoint = "/graphql"
}));

app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = BookGraphqlExecutor.Execute(request.Query, books);
    return response.HasErrors ? Results.BadRequest(response) : Results.Ok(response);
});

app.Run();

record GraphqlRequest(string? Query);
