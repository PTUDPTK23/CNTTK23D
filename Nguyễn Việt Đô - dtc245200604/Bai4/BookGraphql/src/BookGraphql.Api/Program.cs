var builder = WebApplication.CreateBuilder(args);
if (string.IsNullOrWhiteSpace(builder.Configuration["urls"]))
{
    builder.WebHost.UseUrls("http://localhost:5200");
}

const string GraphqlEndpoint = "/graphql";
var app = builder.Build();
app.MapGet("/", () => Results.Ok(new { service = "BookGraphqlApi", graphqlEndpoint = GraphqlEndpoint }));
app.MapPost(GraphqlEndpoint, (GraphqlRequest request) =>
{
    var response = BookQueries.ExecuteQuery(request.Query);
    return response.HasErrors ? Results.BadRequest(response) : Results.Ok(response);
});

app.Run();

sealed record GraphqlRequest(string? Query);
