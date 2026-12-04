var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.MapGet("/", () => Results.Ok(new { service = "EduSubmitGraphqlApi", graphqlEndpoint = "/graphql" }));
app.Run();
