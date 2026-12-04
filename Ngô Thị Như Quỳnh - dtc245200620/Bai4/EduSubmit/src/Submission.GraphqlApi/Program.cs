var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(builder.Configuration["urls"] ?? "http://localhost:5000");
var app = builder.Build();
var assignments = EduData.Create();
// Tao executor mot lan; moi request dung lai cung kho du lieu trong bo nho.
var executor = new SimpleGraphqlExecutor(assignments);
app.MapGet("/", () => Results.Ok(new { service = "EduSubmitGraphqlApi", graphqlEndpoint = "/graphql" }));
app.MapGet("/api/assignments", () => Results.Ok(assignments));
app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = executor.Execute(request.Query);
    return response.HasErrors ? Results.BadRequest(response) : Results.Ok(response);
});
app.Run();
