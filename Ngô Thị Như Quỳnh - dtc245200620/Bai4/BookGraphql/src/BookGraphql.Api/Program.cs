var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(builder.Configuration["urls"] ?? "http://localhost:5200");
var app = builder.Build();
var books = BookData.Create();
app.MapGet("/", () => Results.Ok(new { service = "BookGraphqlApi", graphqlEndpoint = "/graphql" }));
app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = ExecuteQuery(request.Query, books);
    return response.HasErrors ? Results.BadRequest(response) : Results.Ok(response);
});
app.Run();

static GraphqlResponse ExecuteQuery(string? query, List<Book> books) =>
    GraphqlResponse.FromError("Buoc 3: chua cai dat bo thuc thi.");
