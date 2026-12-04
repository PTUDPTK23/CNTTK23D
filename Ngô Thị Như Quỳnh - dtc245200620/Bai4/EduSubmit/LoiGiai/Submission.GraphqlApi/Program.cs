var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(builder.Configuration["urls"] ?? "http://localhost:5300");
var app = builder.Build();
var executor = new NestedExecutor(EduData.Create());
app.MapGet("/", () => Results.Ok(new { service = "EduSubmit-BT2-Nested", graphqlEndpoint = "/graphql" }));
app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var result = executor.Execute(request.Query);
    return result.HasErrors ? Results.BadRequest(result) : Results.Ok(result);
});
app.Run();
