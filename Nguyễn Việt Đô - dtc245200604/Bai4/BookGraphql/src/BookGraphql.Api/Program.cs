var builder = WebApplication.CreateBuilder(args);
if (string.IsNullOrWhiteSpace(builder.Configuration["urls"]))
{
    builder.WebHost.UseUrls("http://localhost:5200");
}

var app = builder.Build();
app.MapGet("/", () => Results.Ok(new { service = "BookGraphqlApi", graphqlEndpoint = "/graphql" }));

app.Run();
